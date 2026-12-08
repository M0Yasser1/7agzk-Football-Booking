using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Project_MVC.Data;
using Project_MVC.Models;
using Project_MVC.ViewModels;

namespace Project_MVC.Services
{
    /// <summary>
    /// Field booking workflow: availability, booking, demo payment, cancellation and auto-expiry.
    /// Every state change uses a conditional UPDATE inside a transaction, so two customers
    /// (or a customer and the auto-cancel job) can never take the same slot or booking at once.
    /// </summary>
    public class BookingService
    {
        private readonly AppDbContext _db;
        private readonly BookingOptions _options;
        private readonly ILogger<BookingService> _logger;

        public BookingService(AppDbContext db, IOptions<BookingOptions> options, ILogger<BookingService> logger)
        {
            _db = db;
            _options = options.Value;
            _logger = logger;
        }

        public BookingOptions Options => _options;
        private static DateTime Now => DateTime.Now;
        private TimeSpan PaymentTimeout => TimeSpan.FromMinutes(_options.PaymentTimeoutMinutes);

        public DateOnly Today => DateOnly.FromDateTime(Now);
        public DateOnly LastBookableDate => Today.AddDays(_options.MaxDaysAhead);

        // ------------------------------------------------------------------ availability

        public async Task<List<SlotViewModel>> GetSlotsAsync(int fieldId, DateOnly date)
        {
            await ExpirePendingBookingsAsync();

            var field = await _db.Fields.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fieldId);
            if (field == null) return new();

            var slots = await _db.TimeSlots.AsNoTracking()
                .Where(t => t.FieldId == fieldId && t.Date == date)
                .OrderBy(t => t.StartTime)
                .ToListAsync();

            var sessions = await GetTrainingIntervalsAsync(fieldId, date);
            var price = field.Price;
            var now = Now;
            var outOfRange = date < Today || date > LastBookableDate;

            return slots.Select(slot =>
            {
                var start = SlotTime.Start(slot);
                var end = SlotTime.End(slot);

                string state;
                if (slot.BookingId != null || slot.Status is SlotStatuses.Reserved or SlotStatuses.Booked)
                    state = "booked";
                else if (field.Status != FieldStatuses.Active || slot.Status == SlotStatuses.Unavailable || outOfRange)
                    state = "unavailable";
                else if (start <= now)
                    state = "past";
                else if (sessions.Any(s => SlotTime.Overlaps(start, end, s.Start, s.End)))
                    state = "training";
                else
                    state = "available";

                return new SlotViewModel
                {
                    Id = slot.Id,
                    Start = slot.StartTime.ToString("HH:mm"),
                    End = slot.EndTime.ToString("HH:mm"),
                    Label = SlotTime.Label(slot.StartTime, slot.EndTime),
                    ShortLabel = SlotTime.ShortLabel(slot.StartTime, slot.EndTime),
                    Period = SlotTime.Period(slot.StartTime, slot.EndTime),
                    State = state,
                    Price = state == "booked" ? slot.price : price
                };
            }).ToList();
        }

        /// <summary>Training sessions on this field that touch the given day (used in both directions of the conflict check).</summary>
        public async Task<List<(DateTime Start, DateTime End)>> GetTrainingIntervalsAsync(int fieldId, DateOnly date)
        {
            var dayStart = date.ToDateTime(TimeOnly.MinValue);
            var dayEnd = dayStart.AddDays(1);
            var sessions = await _db.TrainingSessions.AsNoTracking()
                .Where(s => s.FieldId == fieldId && s.StartTime < dayEnd && s.EndTime > dayStart)
                .Select(s => new { s.StartTime, s.EndTime })
                .ToListAsync();
            return sessions.Select(s => (s.StartTime, s.EndTime)).ToList();
        }

        // ------------------------------------------------------------------ create booking

        public async Task<ServiceResult> CreateBookingAsync(int userId, int fieldId, DateOnly date, IEnumerable<int> slotIds)
        {
            var ids = slotIds.Distinct().ToList();
            if (ids.Count == 0)
                return ServiceResult.Fail("Please select at least one available hour.");
            if (date < Today || date > LastBookableDate)
                return ServiceResult.Fail($"Bookings are open from today up to {_options.MaxDaysAhead} days ahead.");

            await ExpirePendingBookingsAsync();

            var field = await _db.Fields.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fieldId);
            if (field == null)
                return ServiceResult.Fail("This field does not exist.");
            if (field.Status != FieldStatuses.Active)
                return ServiceResult.Fail("This field is not available for booking right now.");

            var slots = await _db.TimeSlots.AsNoTracking()
                .Where(t => ids.Contains(t.Id))
                .ToListAsync();

            if (slots.Count != ids.Count || slots.Any(s => s.FieldId != fieldId || s.Date != date))
                return ServiceResult.Fail("The selected hours are not valid for this field and date.");

            // Any available hours of the same field and day can be booked together — gaps are allowed.
            slots = slots.OrderBy(s => s.StartTime).ToList();

            if (slots.Any(s => s.BookingId != null || s.Status != SlotStatuses.Available))
                return ServiceResult.Fail("One or more of the selected hours are no longer available. Please choose again.");

            var now = Now;
            if (slots.Any(s => SlotTime.Start(s) <= now))
                return ServiceResult.Fail("You cannot book an hour that has already started.");

            var training = await GetTrainingIntervalsAsync(fieldId, date);
            if (slots.Any(s => training.Any(t => SlotTime.Overlaps(SlotTime.Start(s), SlotTime.End(s), t.Start, t.End))))
                return ServiceResult.Fail("A training session is scheduled on this field during one of the selected hours.");

            var price = field.Price;

            await using var tx = await _db.Database.BeginTransactionAsync();

            var booking = new Booking
            {
                UserId = userId,
                CreatedAt = Now,
                Status = BookingStatuses.Pending
            };
            _db.Bookings.Add(booking);
            await _db.SaveChangesAsync();

            // Atomic claim: only rows that are still free are updated. If another customer
            // took any of them first, the affected row count will not match and we roll back.
            var claimed = await _db.TimeSlots
                .Where(t => ids.Contains(t.Id) && t.BookingId == null && t.Status == SlotStatuses.Available)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.BookingId, (int?)booking.Id)
                    .SetProperty(t => t.Status, SlotStatuses.Reserved)
                    .SetProperty(t => t.price, price));

            if (claimed != ids.Count)
            {
                await tx.RollbackAsync();
                _db.ChangeTracker.Clear();
                return ServiceResult.Fail("Sorry, one or more of the selected hours were just booked by another customer. Please choose again.");
            }

            await tx.CommitAsync();
            _logger.LogInformation("Booking {BookingId} created by user {UserId} for {Count} slot(s).", booking.Id, userId, ids.Count);
            return ServiceResult.Ok(booking.Id);
        }

        // ------------------------------------------------------------------ demo payment

        /// <param name="userId">The customer paying, or null when an admin confirms a payment at the club.</param>
        public async Task<ServiceResult> PayAsync(int bookingId, int? userId, string method)
        {
            await ExpirePendingBookingsAsync();

            var booking = await _db.Bookings.AsNoTracking()
                .Include(b => b.timeslots)
                .FirstOrDefaultAsync(b => b.Id == bookingId && (userId == null || b.UserId == userId));

            if (booking == null)
                return ServiceResult.Fail("Booking not found.");
            if (booking.Status == BookingStatuses.Paid)
                return ServiceResult.Fail("This booking is already paid.");
            if (booking.Status == BookingStatuses.Cancelled)
                return ServiceResult.Fail("This booking was cancelled (the payment time limit may have expired). Please book again.");
            if (booking.timeslots.Count == 0)
                return ServiceResult.Fail("This booking has no hours attached.");

            var cutoff = Now - PaymentTimeout;

            await using var tx = await _db.Database.BeginTransactionAsync();

            var updated = await _db.Bookings
                .Where(b => b.Id == bookingId && b.Status == BookingStatuses.Pending && b.CreatedAt > cutoff)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Status, BookingStatuses.Paid));

            if (updated != 1)
            {
                await tx.RollbackAsync();
                return ServiceResult.Fail("The payment time limit for this booking has expired. Please book again.");
            }

            _db.Payments.Add(new Payment
            {
                BookingId = bookingId,
                PaiedAt = Now,
                Status = PaymentStatuses.Paid,
                Amount = booking.timeslots.Sum(t => t.price),
                Method = method,
                TransactionRef = NewTransactionRef(method)
            });
            await _db.SaveChangesAsync();

            await _db.TimeSlots
                .Where(t => t.BookingId == bookingId)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, SlotStatuses.Booked));

            await tx.CommitAsync();
            _logger.LogInformation("Booking {BookingId} paid ({Method}).", bookingId, method);
            return ServiceResult.Ok(bookingId);
        }

        /// <summary>Unique payment reference. Payments are simulated: no external gateway is called.</summary>
        public static string NewTransactionRef(string method) =>
            $"{(method == PaymentMethods.PayPal ? "PP" : "CASH")}-{DateTime.Now:yyyyMMddHHmmss}-{Convert.ToHexString(RandomNumberGenerator.GetBytes(3))}";

        // ------------------------------------------------------------------ cancellation

        /// <param name="userId">Customers may cancel only their own Pending bookings; pass null for an admin (Pending or Paid).</param>
        public async Task<ServiceResult> CancelAsync(int bookingId, int? userId)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            var query = _db.Bookings.Where(b => b.Id == bookingId && b.Status != BookingStatuses.Cancelled);
            if (userId != null)
                query = query.Where(b => b.UserId == userId && b.Status == BookingStatuses.Pending);

            var updated = await query.ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Status, BookingStatuses.Cancelled)
                .SetProperty(b => b.DeleteDate, Now));

            if (updated != 1)
            {
                await tx.RollbackAsync();
                return ServiceResult.Fail(userId == null
                    ? "This booking cannot be cancelled."
                    : "Only bookings that are still waiting for payment can be cancelled.");
            }

            await ReleaseSlotsAsync(bookingId);

            await _db.Payments
                .Where(p => p.BookingId == bookingId && p.Status == PaymentStatuses.Paid)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PaymentStatuses.Refunded));

            await tx.CommitAsync();
            return ServiceResult.Ok(bookingId);
        }

        private Task<int> ReleaseSlotsAsync(int bookingId) =>
            _db.TimeSlots
                .Where(t => t.BookingId == bookingId)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.BookingId, (int?)null)
                    .SetProperty(t => t.Status, SlotStatuses.Available));

        /// <summary>Cancels Pending bookings older than the payment time limit and frees their hours.</summary>
        public async Task<int> ExpirePendingBookingsAsync(CancellationToken ct = default)
        {
            var cutoff = Now - PaymentTimeout;
            var expiredIds = await _db.Bookings
                .Where(b => b.Status == BookingStatuses.Pending && b.CreatedAt <= cutoff)
                .Select(b => b.Id)
                .ToListAsync(ct);

            var count = 0;
            foreach (var id in expiredIds)
            {
                await using var tx = await _db.Database.BeginTransactionAsync(ct);
                var updated = await _db.Bookings
                    .Where(b => b.Id == id && b.Status == BookingStatuses.Pending && b.CreatedAt <= cutoff)
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(b => b.Status, BookingStatuses.Cancelled)
                        .SetProperty(b => b.DeleteDate, Now), ct);

                if (updated == 1)
                {
                    await ReleaseSlotsAsync(id);
                    count++;
                }
                await tx.CommitAsync(ct);
            }

            if (count > 0)
                _logger.LogInformation("Auto-cancelled {Count} unpaid booking(s).", count);
            return count;
        }

        // ------------------------------------------------------------------ queries

        public IQueryable<Booking> BookingsWithDetails() =>
            _db.Bookings.AsNoTracking()
                .Include(b => b.user)
                .Include(b => b.payment)
                .Include(b => b.timeslots).ThenInclude(t => t.field)
                .AsSplitQuery();

        public async Task<BookingSummaryViewModel?> GetSummaryAsync(int bookingId, int? userId)
        {
            var booking = await BookingsWithDetails()
                .FirstOrDefaultAsync(b => b.Id == bookingId && (userId == null || b.UserId == userId));
            return booking == null ? null : ToSummary(booking);
        }

        public async Task<List<BookingSummaryViewModel>> GetUserBookingsAsync(int userId)
        {
            await ExpirePendingBookingsAsync();
            var bookings = await BookingsWithDetails()
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
            return bookings.Select(ToSummary).ToList();
        }

        public BookingSummaryViewModel ToSummary(Booking b)
        {
            var slots = b.timeslots.OrderBy(t => t.StartTime).ToList();
            var first = slots.FirstOrDefault();

            return new BookingSummaryViewModel
            {
                Id = b.Id,
                CustomerName = b.user?.Name ?? string.Empty,
                CustomerEmail = b.user?.Email ?? string.Empty,
                CustomerPhone = b.user?.Phone ?? string.Empty,
                FieldId = first?.FieldId,
                FieldName = first?.field?.Name,
                FieldType = first?.field?.Type,
                FieldImage = first?.field?.FieldImage,
                Date = first?.Date,
                TimeLabel = first == null ? null : SlotTime.RangesLabel(slots),
                Hours = slots.Count,
                Total = b.payment?.Amount ?? slots.Sum(t => t.price),
                Status = b.Status,
                CreatedAt = b.CreatedAt,
                CancelledAt = b.DeleteDate,
                ExpiresAt = b.Status == BookingStatuses.Pending ? b.CreatedAt + PaymentTimeout : null,
                PaymentRef = b.payment?.TransactionRef,
                PaymentMethod = b.payment?.Method,
                PaymentStatus = b.payment?.Status,
                PaidAt = b.payment?.PaiedAt
            };
        }
    }
}
