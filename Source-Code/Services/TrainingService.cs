using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Project_MVC.Data;
using Project_MVC.Models;
using Project_MVC.ViewModels;

namespace Project_MVC.Services
{
    /// <summary>
    /// Group training: sessions (admin), bookings up to MaxPlayer (customers), PayPal payment,
    /// cancellation and auto-expiry of unpaid training bookings.
    /// </summary>
    public class TrainingService
    {
        private readonly AppDbContext _db;
        private readonly BookingOptions _options;
        private readonly ILogger<TrainingService> _logger;

        public TrainingService(AppDbContext db, IOptions<BookingOptions> options, ILogger<TrainingService> logger)
        {
            _db = db;
            _options = options.Value;
            _logger = logger;
        }

        private static DateTime Now => DateTime.Now;
        private TimeSpan PaymentTimeout => TimeSpan.FromMinutes(_options.PaymentTimeoutMinutes);

        private static IQueryable<TrainingBooking> Active(IQueryable<TrainingBooking> q) =>
            q.Where(b => b.Status != BookingStatuses.Cancelled);

        // ------------------------------------------------------------------ public listing

        public async Task<List<TrainingSessionCardViewModel>> GetUpcomingAsync(int? userId)
        {
            await ExpirePendingAsync();
            var now = Now;
            var until = now.AddDays(_options.MaxDaysAhead);

            var sessions = await _db.TrainingSessions.AsNoTracking()
                .Where(s => s.StartTime > now && s.StartTime <= until)
                .OrderBy(s => s.StartTime)
                .Select(s => new
                {
                    s.Id, s.CoachId, CoachName = s.Coach.FullName, s.Coach.CoachImage,
                    FieldName = s.field.Name, FieldType = s.field.Type,
                    s.StartTime, s.EndTime, s.price, s.MaxPlayer,
                    Booked = s.trainingBookings.Count(b => b.Status != BookingStatuses.Cancelled),
                    Mine = userId == null ? null : s.trainingBookings
                        .Where(b => b.UserId == userId && b.Status != BookingStatuses.Cancelled)
                        .Select(b => new { b.Id, b.Status })
                        .FirstOrDefault()
                })
                .ToListAsync();

            return sessions.Select(s => new TrainingSessionCardViewModel
            {
                Id = s.Id,
                CoachId = s.CoachId,
                CoachName = s.CoachName,
                CoachImage = s.CoachImage,
                FieldName = s.FieldName,
                FieldType = s.FieldType,
                Start = s.StartTime,
                End = s.EndTime,
                Price = s.price,
                MaxPlayer = s.MaxPlayer,
                Booked = s.Booked,
                UserBookingId = s.Mine?.Id,
                UserBookingStatus = s.Mine?.Status
            }).ToList();
        }

        /// <summary>Upcoming sessions (within the booking window) per coach id.</summary>
        public async Task<Dictionary<int, int>> GetUpcomingCountsByCoachAsync()
        {
            var now = Now;
            var until = now.AddDays(_options.MaxDaysAhead);
            return await _db.TrainingSessions.AsNoTracking()
                .Where(s => s.StartTime > now && s.StartTime <= until)
                .GroupBy(s => s.CoachId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);
        }

        // ------------------------------------------------------------------ admin: sessions

        /// <summary>Checks a session against the rules. Returns an error message, or null when it is valid.</summary>
        private async Task<string?> ValidateSessionAsync(TrainingSessionFormViewModel input, DateTime start, DateTime end,
            int? excludeId, bool isNew)
        {
            if (isNew && start <= Now)
                return "The session must start in the future.";

            // 1) another training session on the same field
            var fieldClash = await _db.TrainingSessions.AsNoTracking()
                .AnyAsync(s => s.Id != (excludeId ?? 0) && s.FieldId == input.FieldId
                               && s.StartTime < end && start < s.EndTime);
            if (fieldClash)
                return "Another training session already uses this field at that time.";

            // 2) the same coach in two places
            var coachClash = await _db.TrainingSessions.AsNoTracking()
                .AnyAsync(s => s.Id != (excludeId ?? 0) && s.CoachId == input.CoachId
                               && s.StartTime < end && start < s.EndTime);
            if (coachClash)
                return "This coach already has another session at that time.";

            // 3) customer field bookings on the same field (Reserved or Booked hours)
            var firstDay = DateOnly.FromDateTime(start).AddDays(-1);
            var lastDay = DateOnly.FromDateTime(end);
            var bookedSlots = await _db.TimeSlots.AsNoTracking()
                .Where(t => t.FieldId == input.FieldId && t.BookingId != null && t.Date >= firstDay && t.Date <= lastDay)
                .ToListAsync();
            if (bookedSlots.Any(t => SlotTime.Overlaps(start, end, SlotTime.Start(t), SlotTime.End(t))))
                return "Customers have already booked this field during that time. Choose another time or field.";

            return null;
        }

        public async Task<ServiceResult> CreateSessionAsync(TrainingSessionFormViewModel input)
        {
            var coach = await _db.Coaches.FindAsync(input.CoachId);
            if (coach == null) return ServiceResult.Fail("Please choose a coach.");
            if (!await _db.Fields.AnyAsync(f => f.Id == input.FieldId)) return ServiceResult.Fail("Please choose a field.");

            var start = input.Date!.Value.ToDateTime(input.StartTime!.Value);
            var end = start.AddMinutes(input.DurationMinutes);

            var error = await ValidateSessionAsync(input, start, end, null, isNew: true);
            if (error != null) return ServiceResult.Fail(error);

            var session = new TrainingSession
            {
                CoachId = coach.Id,
                FieldId = input.FieldId!.Value,
                StartTime = start,
                EndTime = end,
                MaxPlayer = input.MaxPlayer,
                price = coach.Price
            };
            _db.TrainingSessions.Add(session);
            await _db.SaveChangesAsync();
            return ServiceResult.Ok(session.Id);
        }

        public async Task<ServiceResult> UpdateSessionAsync(int id, TrainingSessionFormViewModel input)
        {
            var coach = await _db.Coaches.FindAsync(input.CoachId);
            if (coach == null) return ServiceResult.Fail("Please choose a coach.");
            if (!await _db.Fields.AnyAsync(f => f.Id == input.FieldId)) return ServiceResult.Fail("Please choose a field.");

            var start = input.Date!.Value.ToDateTime(input.StartTime!.Value);
            var end = start.AddMinutes(input.DurationMinutes);

            await using var tx = await _db.Database.BeginTransactionAsync();
            await LockSessionAsync(id);

            var session = await _db.TrainingSessions.FirstOrDefaultAsync(s => s.Id == id);
            if (session == null) return ServiceResult.Fail("Training session not found.");

            var timeChanged = session.StartTime != start;
            var error = await ValidateSessionAsync(input, start, end, id, isNew: timeChanged);
            if (error != null) return ServiceResult.Fail(error);

            var active = await Active(_db.TrainingBookings).CountAsync(b => b.TrainingSessionId == id);
            if (input.MaxPlayer < active)
                return ServiceResult.Fail($"{active} player(s) already booked this session, so the maximum cannot be lower than {active}.");

            session.CoachId = coach.Id;
            session.FieldId = input.FieldId!.Value;
            session.StartTime = start;
            session.EndTime = end;
            session.MaxPlayer = input.MaxPlayer;
            session.price = coach.Price;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return ServiceResult.Ok(id);
        }

        public async Task<ServiceResult> DeleteSessionAsync(int id)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();
            await LockSessionAsync(id);

            var session = await _db.TrainingSessions.FirstOrDefaultAsync(s => s.Id == id);
            if (session == null) return ServiceResult.Fail("Training session not found.");

            var active = await Active(_db.TrainingBookings).CountAsync(b => b.TrainingSessionId == id);
            if (active > 0)
                return ServiceResult.Fail($"{active} player(s) booked this session. Cancel their bookings first, then delete it.");

            // Remove cancelled bookings (and their refunded payments) that still point to this session.
            var cancelledIds = await _db.TrainingBookings.Where(b => b.TrainingSessionId == id).Select(b => b.Id).ToListAsync();
            await _db.PaymentTrainings.Where(p => cancelledIds.Contains(p.TrainingBookingId)).ExecuteDeleteAsync();
            await _db.TrainingBookings.Where(b => b.TrainingSessionId == id).ExecuteDeleteAsync();

            _db.TrainingSessions.Remove(session);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return ServiceResult.Ok(id);
        }

        /// <summary>A coach's new price applies to all of their sessions that have not started yet.</summary>
        public Task<int> ApplyCoachPriceAsync(int coachId, double price)
        {
            var now = Now;
            return _db.TrainingSessions
                .Where(s => s.CoachId == coachId && s.StartTime > now)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.price, price));
        }

        /// <summary>Row lock on the session so capacity checks and bookings cannot interleave.</summary>
        private Task LockSessionAsync(int sessionId) =>
            _db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT Id FROM TrainingSessions WITH (UPDLOCK, HOLDLOCK) WHERE Id = {sessionId}");

        // ------------------------------------------------------------------ customer: book / pay / cancel

        public async Task<ServiceResult> BookAsync(int userId, int sessionId)
        {
            await ExpirePendingAsync();

            await using var tx = await _db.Database.BeginTransactionAsync();
            await LockSessionAsync(sessionId);

            var session = await _db.TrainingSessions.AsNoTracking().FirstOrDefaultAsync(s => s.Id == sessionId);
            if (session == null)
                return ServiceResult.Fail("This training session does not exist.");
            if (session.StartTime <= Now)
                return ServiceResult.Fail("This training session has already started.");

            var mine = await Active(_db.TrainingBookings)
                .FirstOrDefaultAsync(b => b.TrainingSessionId == sessionId && b.UserId == userId);
            if (mine != null)
                return mine.Status == BookingStatuses.Pending
                    ? ServiceResult.Fail("You already reserved a place in this session. Complete the payment from My bookings.")
                    : ServiceResult.Fail("You already booked this training session.");

            var booked = await Active(_db.TrainingBookings).CountAsync(b => b.TrainingSessionId == sessionId);
            if (booked >= session.MaxPlayer)
                return ServiceResult.Fail("Sorry, this training session is full.");

            var booking = new TrainingBooking
            {
                UserId = userId,
                TrainingSessionId = sessionId,
                CreatedAt = Now,
                Status = BookingStatuses.Pending
            };
            _db.TrainingBookings.Add(booking);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            _logger.LogInformation("Training booking {Id} created by user {UserId} for session {SessionId}.", booking.Id, userId, sessionId);
            return ServiceResult.Ok(booking.Id);
        }

        /// <param name="userId">The customer paying, or null when an admin confirms a payment at the club.</param>
        public async Task<ServiceResult> PayAsync(int bookingId, int? userId, string method)
        {
            await ExpirePendingAsync();

            var booking = await _db.TrainingBookings.AsNoTracking()
                .Include(b => b.trainingSession)
                .FirstOrDefaultAsync(b => b.Id == bookingId && (userId == null || b.UserId == userId));
            if (booking == null) return ServiceResult.Fail("Training booking not found.");
            if (booking.Status == BookingStatuses.Paid) return ServiceResult.Fail("This training booking is already paid.");
            if (booking.Status == BookingStatuses.Cancelled)
                return ServiceResult.Fail("This training booking was cancelled (the payment time limit may have expired). Please book again.");

            var cutoff = Now - PaymentTimeout;
            await using var tx = await _db.Database.BeginTransactionAsync();

            var updated = await _db.TrainingBookings
                .Where(b => b.Id == bookingId && b.Status == BookingStatuses.Pending && b.CreatedAt > cutoff)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Status, BookingStatuses.Paid));
            if (updated != 1)
            {
                await tx.RollbackAsync();
                return ServiceResult.Fail("The payment time limit for this training booking has expired. Please book again.");
            }

            _db.PaymentTrainings.Add(new PaymentTraining
            {
                TrainingBookingId = bookingId,
                PaiedAt = Now,
                Status = PaymentStatuses.Paid,
                Amount = booking.trainingSession.price,
                Method = method,
                TransactionRef = BookingService.NewTransactionRef(method)
            });
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return ServiceResult.Ok(bookingId);
        }

        /// <param name="userId">Customers may cancel only their own Pending bookings; pass null for an admin (Pending or Paid).</param>
        public async Task<ServiceResult> CancelAsync(int bookingId, int? userId)
        {
            await using var tx = await _db.Database.BeginTransactionAsync();

            var query = _db.TrainingBookings.Where(b => b.Id == bookingId && b.Status != BookingStatuses.Cancelled);
            if (userId != null)
                query = query.Where(b => b.UserId == userId && b.Status == BookingStatuses.Pending);

            var updated = await query.ExecuteUpdateAsync(s => s
                .SetProperty(b => b.Status, BookingStatuses.Cancelled)
                .SetProperty(b => b.DeleteDate, Now));
            if (updated != 1)
            {
                await tx.RollbackAsync();
                return ServiceResult.Fail(userId == null
                    ? "This training booking cannot be cancelled."
                    : "Only training bookings that are still waiting for payment can be cancelled.");
            }

            await _db.PaymentTrainings
                .Where(p => p.TrainingBookingId == bookingId && p.Status == PaymentStatuses.Paid)
                .ExecuteUpdateAsync(s => s.SetProperty(p => p.Status, PaymentStatuses.Refunded));

            await tx.CommitAsync();
            return ServiceResult.Ok(bookingId);
        }

        /// <summary>Cancels unpaid training bookings older than the payment time limit, freeing their places.</summary>
        public async Task<int> ExpirePendingAsync(CancellationToken ct = default)
        {
            var cutoff = Now - PaymentTimeout;
            var count = await _db.TrainingBookings
                .Where(b => b.Status == BookingStatuses.Pending && b.CreatedAt <= cutoff)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(b => b.Status, BookingStatuses.Cancelled)
                    .SetProperty(b => b.DeleteDate, Now), ct);
            if (count > 0)
                _logger.LogInformation("Auto-cancelled {Count} unpaid training booking(s).", count);
            return count;
        }

        // ------------------------------------------------------------------ queries

        private IQueryable<TrainingBooking> BookingsWithDetails() =>
            _db.TrainingBookings.AsNoTracking()
                .Include(b => b.user)
                .Include(b => b.paymentTraining)
                .Include(b => b.trainingSession).ThenInclude(s => s.Coach)
                .Include(b => b.trainingSession).ThenInclude(s => s.field)
                .AsSplitQuery();

        public async Task<TrainingBookingSummaryViewModel?> GetSummaryAsync(int bookingId, int? userId)
        {
            var b = await BookingsWithDetails()
                .FirstOrDefaultAsync(x => x.Id == bookingId && (userId == null || x.UserId == userId));
            return b == null ? null : ToSummary(b);
        }

        public async Task<List<TrainingBookingSummaryViewModel>> GetUserBookingsAsync(int userId)
        {
            await ExpirePendingAsync();
            var list = await BookingsWithDetails()
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.CreatedAt)
                .ToListAsync();
            return list.Select(ToSummary).ToList();
        }

        public async Task<List<TrainingBookingSummaryViewModel>> GetSessionBookingsAsync(int sessionId)
        {
            await ExpirePendingAsync();
            var list = await BookingsWithDetails()
                .Where(b => b.TrainingSessionId == sessionId)
                .OrderBy(b => b.Status == BookingStatuses.Cancelled).ThenBy(b => b.CreatedAt)
                .ToListAsync();
            return list.Select(ToSummary).ToList();
        }

        private TrainingBookingSummaryViewModel ToSummary(TrainingBooking b) => new()
        {
            Id = b.Id,
            SessionId = b.TrainingSessionId,
            CustomerName = b.user.Name,
            CustomerEmail = b.user.Email,
            CustomerPhone = b.user.Phone,
            CoachName = b.trainingSession.Coach.FullName,
            CoachImage = b.trainingSession.Coach.CoachImage,
            FieldName = b.trainingSession.field.Name,
            Start = b.trainingSession.StartTime,
            End = b.trainingSession.EndTime,
            Amount = b.paymentTraining?.Amount ?? b.trainingSession.price,
            Status = b.Status,
            CreatedAt = b.CreatedAt,
            ExpiresAt = b.Status == BookingStatuses.Pending ? b.CreatedAt + PaymentTimeout : null,
            PaymentRef = b.paymentTraining?.TransactionRef,
            PaymentMethod = b.paymentTraining?.Method,
            PaymentStatus = b.paymentTraining?.Status
        };
    }
}
