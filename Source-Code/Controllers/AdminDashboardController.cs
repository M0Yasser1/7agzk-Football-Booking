using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_MVC.Data;
using Project_MVC.Models;
using Project_MVC.Services;
using Project_MVC.ViewModels;

namespace Project_MVC.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    [Route("Admin")]
    public class AdminDashboardController : Controller
    {
        private readonly AppDbContext _db;
        private readonly BookingService _bookings;
        private readonly TrainingService _training;

        public AdminDashboardController(AppDbContext db, BookingService bookings, TrainingService training)
        {
            _db = db;
            _bookings = bookings;
            _training = training;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            await _bookings.ExpirePendingBookingsAsync();
            await _training.ExpirePendingAsync();

            var today = DateOnly.FromDateTime(DateTime.Now);
            var monthStart = new DateTime(today.Year, today.Month, 1);
            var weekStart = today.AddDays(-6).ToDateTime(TimeOnly.MinValue);

            var paidPayments = _db.Payments.AsNoTracking().Where(p => p.Status == PaymentStatuses.Paid);

            // Revenue per field: each paid booking's amount is attributed to the field of its slots.
            var perField = await paidPayments
                .Select(p => new
                {
                    p.Amount,
                    FieldName = p.booking.timeslots.Select(t => t.field.Name).FirstOrDefault()
                })
                .ToListAsync();

            var paidTraining = _db.PaymentTrainings.AsNoTracking().Where(p => p.Status == PaymentStatuses.Paid);
            var perCoach = await paidTraining
                .Select(p => new { p.Amount, CoachName = p.trainingBooking.trainingSession.Coach.FullName })
                .ToListAsync();

            var last7 = (await paidPayments
                    .Where(p => p.PaiedAt >= weekStart)
                    .Select(p => new { p.PaiedAt, p.Amount })
                    .ToListAsync())
                .Concat(await paidTraining
                    .Where(p => p.PaiedAt >= weekStart)
                    .Select(p => new { p.PaiedAt, p.Amount })
                    .ToListAsync())
                .ToList();

            var fieldRevenue = await paidPayments.SumAsync(p => (double?)p.Amount) ?? 0;
            var trainingRevenue = await paidTraining.SumAsync(p => (double?)p.Amount) ?? 0;
            var now = DateTime.Now;

            var recent = await _bookings.BookingsWithDetails()
                .OrderByDescending(b => b.CreatedAt)
                .Take(8)
                .ToListAsync();

            var model = new AdminDashboardViewModel
            {
                FieldsCount = await _db.Fields.CountAsync(),
                CustomersCount = await _db.Users.CountAsync(u => u.Role == Roles.Customer),
                TodayBookings = await _db.Bookings.CountAsync(b => b.Status != BookingStatuses.Cancelled
                                    && b.timeslots.Any(t => t.Date == today)),
                PendingBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatuses.Pending),
                PaidBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatuses.Paid),
                CancelledBookings = await _db.Bookings.CountAsync(b => b.Status == BookingStatuses.Cancelled),
                TotalRevenue = fieldRevenue + trainingRevenue,
                FieldRevenue = fieldRevenue,
                TrainingRevenue = trainingRevenue,
                MonthRevenue = (await paidPayments.Where(p => p.PaiedAt >= monthStart).SumAsync(p => (double?)p.Amount) ?? 0)
                             + (await paidTraining.Where(p => p.PaiedAt >= monthStart).SumAsync(p => (double?)p.Amount) ?? 0),
                UpcomingSessions = await _db.TrainingSessions.CountAsync(s => s.StartTime > now),
                TrainingPlayers = await _db.TrainingBookings.CountAsync(b => b.Status == BookingStatuses.Paid && b.trainingSession.StartTime > now),
                RevenueByField = perField
                    .GroupBy(x => x.FieldName ?? "—")
                    .Select(g => new RevenueRow { Label = g.Key, Bookings = g.Count(), Revenue = g.Sum(x => x.Amount) })
                    .Concat(perCoach
                        .GroupBy(x => x.CoachName)
                        .Select(g => new RevenueRow { Label = "Training · " + g.Key, Bookings = g.Count(), Revenue = g.Sum(x => x.Amount) }))
                    .OrderByDescending(r => r.Revenue)
                    .ToList(),
                RevenueLast7Days = Enumerable.Range(0, 7)
                    .Select(i => today.AddDays(-6 + i))
                    .Select(d => new RevenueRow
                    {
                        Label = d.ToString("ddd d MMM"),
                        Bookings = last7.Count(p => DateOnly.FromDateTime(p.PaiedAt) == d),
                        Revenue = last7.Where(p => DateOnly.FromDateTime(p.PaiedAt) == d).Sum(p => p.Amount)
                    })
                    .ToList(),
                RecentBookings = recent.Select(_bookings.ToSummary).ToList(),
                FieldPrices = await _db.Fields.AsNoTracking().OrderBy(f => f.Name).ToListAsync(),
                CoachPrices = await _db.Coaches.AsNoTracking().OrderBy(c => c.FullName).ToListAsync()
            };

            return View(model);
        }
    }
}
