using Microsoft.EntityFrameworkCore;
using Project_MVC.Data;
using Project_MVC.Models;
using Project_MVC.ViewModels;

namespace Project_MVC.Services
{
    /// <summary>Admin management of the hourly time slots of each field.</summary>
    public class TimeSlotService
    {
        private const int MaxGenerateDays = 62;

        private readonly AppDbContext _db;
        private readonly BookingService _bookings;

        public TimeSlotService(AppDbContext db, BookingService bookings)
        {
            _db = db;
            _bookings = bookings;
        }

        public async Task<List<AdminSlotRowViewModel>> GetDaySlotsAsync(int fieldId, DateOnly date)
        {
            await _bookings.ExpirePendingBookingsAsync();

            var slots = await _db.TimeSlots.AsNoTracking()
                .Include(t => t.booking).ThenInclude(b => b!.user)
                .Where(t => t.FieldId == fieldId && t.Date == date)
                .OrderBy(t => t.StartTime)
                .ToListAsync();

            var training = await _bookings.GetTrainingIntervalsAsync(fieldId, date);

            return slots.Select(s => new AdminSlotRowViewModel
            {
                Slot = s,
                Label = SlotTime.Label(s.StartTime, s.EndTime),
                CustomerName = s.booking?.user?.Name,
                BookingStatus = s.booking?.Status,
                OverlapsTraining = training.Any(t => SlotTime.Overlaps(SlotTime.Start(s), SlotTime.End(s), t.Start, t.End))
            }).ToList();
        }

        /// <summary>Creates one-hour slots for every day in the range; hours that already exist or clash are skipped.</summary>
        public async Task<(int Created, int Skipped, string? Error)> GenerateAsync(SlotGenerateViewModel input)
        {
            var field = await _db.Fields.FindAsync(input.FieldId);
            if (field == null) return (0, 0, "Please choose a field.");
            if (input.ToDate < input.FromDate) return (0, 0, "\"To date\" must be on or after \"From date\".");
            if (input.ToDate.DayNumber - input.FromDate.DayNumber + 1 > MaxGenerateDays)
                return (0, 0, $"You can generate slots for up to {MaxGenerateDays} days at a time.");
            if (input.ToHour <= input.FromHour) return (0, 0, "Closing hour must be after opening hour.");

            var price = field.Price;
            var now = DateTime.Now;

            var existing = await _db.TimeSlots.AsNoTracking()
                .Where(t => t.FieldId == field.Id && t.Date >= input.FromDate && t.Date <= input.ToDate)
                .ToListAsync();

            var rangeStart = input.FromDate.ToDateTime(TimeOnly.MinValue);
            var rangeEnd = input.ToDate.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var training = await _db.TrainingSessions.AsNoTracking()
                .Where(s => s.FieldId == field.Id && s.StartTime < rangeEnd && s.EndTime > rangeStart)
                .Select(s => new { s.StartTime, s.EndTime })
                .ToListAsync();

            int created = 0, skipped = 0;
            for (var date = input.FromDate; date <= input.ToDate; date = date.AddDays(1))
            {
                for (var hour = input.FromHour; hour < input.ToHour; hour++)
                {
                    var startTime = new TimeOnly(hour, 0);
                    var endTime = new TimeOnly((hour + 1) % 24, 0);
                    var start = SlotTime.Start(date, startTime);
                    var end = SlotTime.End(date, startTime, endTime);

                    var clash = start <= now
                        || existing.Any(e => e.Date == date && SlotTime.Overlaps(start, end, SlotTime.Start(e), SlotTime.End(e)))
                        || training.Any(t => SlotTime.Overlaps(start, end, t.StartTime, t.EndTime));

                    if (clash) { skipped++; continue; }

                    _db.TimeSlots.Add(new TimeSlot
                    {
                        FieldId = field.Id,
                        Date = date,
                        StartTime = startTime,
                        EndTime = endTime,
                        price = price,
                        Status = SlotStatuses.Available
                    });
                    created++;
                }
            }

            await _db.SaveChangesAsync();
            return (created, skipped, null);
        }

        public async Task<ServiceResult> CreateAsync(SlotFormViewModel input)
        {
            var field = await _db.Fields.FindAsync(input.FieldId);
            if (field == null) return ServiceResult.Fail("Please choose a field.");

            var error = await ValidateAsync(input, excludeId: null);
            if (error != null) return ServiceResult.Fail(error);

            var slot = new TimeSlot
            {
                FieldId = field.Id,
                Date = input.Date,
                StartTime = input.StartTime,
                EndTime = input.EndTime,
                price = field.Price,
                Status = input.Status
            };
            _db.TimeSlots.Add(slot);
            await _db.SaveChangesAsync();
            return ServiceResult.Ok(slot.Id);
        }

        public async Task<ServiceResult> UpdateAsync(SlotFormViewModel input)
        {
            var slot = await _db.TimeSlots.AsNoTracking().Include(t => t.field).FirstOrDefaultAsync(t => t.Id == input.Id);
            if (slot == null) return ServiceResult.Fail("Time slot not found.");
            if (slot.BookingId != null) return ServiceResult.Fail("This slot belongs to a booking and cannot be edited. Cancel the booking first.");

            input.FieldId = slot.FieldId; // a slot cannot move to another field
            var error = await ValidateAsync(input, excludeId: slot.Id);
            if (error != null) return ServiceResult.Fail(error);

            var price = slot.field.Price;

            // Conditional update: does nothing if a customer booked the slot while the admin was editing it.
            var updated = await _db.TimeSlots
                .Where(t => t.Id == slot.Id && t.BookingId == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(t => t.Date, input.Date)
                    .SetProperty(t => t.StartTime, input.StartTime)
                    .SetProperty(t => t.EndTime, input.EndTime)
                    .SetProperty(t => t.Status, input.Status)
                    .SetProperty(t => t.price, price));

            return updated == 1
                ? ServiceResult.Ok(slot.Id)
                : ServiceResult.Fail("This slot was just booked by a customer and can no longer be edited.");
        }

        public async Task<ServiceResult> DeleteAsync(int id)
        {
            var deleted = await _db.TimeSlots
                .Where(t => t.Id == id && t.BookingId == null)
                .ExecuteDeleteAsync();

            if (deleted == 1) return ServiceResult.Ok(id);

            var exists = await _db.TimeSlots.AnyAsync(t => t.Id == id);
            return ServiceResult.Fail(exists
                ? "This slot belongs to a booking and cannot be deleted. Cancel the booking first."
                : "Time slot not found.");
        }

        private async Task<string?> ValidateAsync(SlotFormViewModel input, int? excludeId)
        {
            if (input.Status != SlotStatuses.Available && input.Status != SlotStatuses.Unavailable)
                return "Status must be Available or Unavailable.";
            if (!SlotTime.IsValidRange(input.StartTime, input.EndTime))
                return "End time must be after start time (use 12:00 AM to end at midnight).";

            var start = SlotTime.Start(input.Date, input.StartTime);
            var end = SlotTime.End(input.Date, input.StartTime, input.EndTime);

            if (excludeId == null && start <= DateTime.Now)
                return "You cannot create a slot in the past.";

            var sameDay = await _db.TimeSlots.AsNoTracking()
                .Where(t => t.FieldId == input.FieldId && t.Date == input.Date && t.Id != (excludeId ?? 0))
                .ToListAsync();
            if (sameDay.Any(t => SlotTime.Overlaps(start, end, SlotTime.Start(t), SlotTime.End(t))))
                return "This time overlaps another slot of the same field on that day.";

            var training = await _bookings.GetTrainingIntervalsAsync(input.FieldId, input.Date);
            if (training.Any(t => SlotTime.Overlaps(start, end, t.Start, t.End)))
                return "This time overlaps a training session on the same field.";

            return null;
        }

        /// <summary>
        /// Applies a new field price to all of its free slots. Slots that already belong to a booking
        /// keep the price the customer booked at.
        /// </summary>
        public Task<int> RepriceFreeSlotsAsync(int fieldId, double price)
        {
            return _db.TimeSlots
                .Where(t => t.FieldId == fieldId && t.BookingId == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.price, price));
        }
    }
}
