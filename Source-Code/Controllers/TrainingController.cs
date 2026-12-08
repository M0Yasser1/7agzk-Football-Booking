using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_MVC.Data;
using Project_MVC.Models;
using Project_MVC.Services;
using Project_MVC.ViewModels;

namespace Project_MVC.Controllers
{
    /// <summary>Customer side of group training: Training Sessions page, book a place, pay with PayPal, cancel.</summary>
    [Authorize(Roles = Roles.Customer)]
    public class TrainingController : Controller
    {
        private readonly TrainingService _training;
        private readonly AppDbContext _db;

        public TrainingController(TrainingService training, AppDbContext db)
        {
            _training = training;
            _db = db;
        }

        // GET /Training            — all upcoming training sessions
        // GET /Training?coachId=2  — the sessions of one coach ("Book Training Session" on a coach card)
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Index(int? coachId)
        {
            var coaches = await _db.Coaches.AsNoTracking().OrderBy(c => c.Id).ToListAsync();
            var selected = coachId == null ? null : coaches.FirstOrDefault(c => c.Id == coachId);
            if (coachId != null && selected == null) return NotFound();

            var userId = User.IsInRole(Roles.Customer) ? User.GetUserId() : (int?)null;
            var sessions = await _training.GetUpcomingAsync(userId);

            return View(new TrainingSessionsPageViewModel
            {
                Coaches = coaches,
                SelectedCoach = selected,
                Sessions = selected == null ? sessions : sessions.Where(s => s.CoachId == selected.Id).ToList(),
                UpcomingSessionsByCoach = sessions.GroupBy(s => s.CoachId).ToDictionary(g => g.Key, g => g.Count())
            });
        }

        // POST /Training/Book/7
        [HttpPost]
        public async Task<IActionResult> Book(int id, int? coachId)
        {
            var result = await _training.BookAsync(User.GetUserId(), id);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Index), new { coachId });
            }
            return RedirectToAction(nameof(Payment), new { id = result.Id });
        }

        // GET /Training/Payment/3
        [HttpGet]
        public async Task<IActionResult> Payment(int id)
        {
            await _training.ExpirePendingAsync();
            var summary = await _training.GetSummaryAsync(id, User.GetUserId());
            if (summary == null) return NotFound();

            if (summary.Status != BookingStatuses.Pending)
            {
                if (summary.Status == BookingStatuses.Cancelled)
                    TempData["Error"] = "This training booking was cancelled because it was not paid within the time limit.";
                return RedirectToAction("Index", "Bookings");
            }
            return View(new TrainingPaymentPageViewModel { Booking = summary });
        }

        // POST /Training/Pay/3  — PayPal is the only payment method (simulated: no real gateway is called)
        [HttpPost]
        public async Task<IActionResult> Pay(int id)
        {
            var result = await _training.PayAsync(id, User.GetUserId(), PaymentMethods.PayPal);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? "Payment confirmed with PayPal. Your place in the training session is booked!"
                : result.Error;
            return RedirectToAction("Index", "Bookings");
        }

        // POST /Training/Cancel/3
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await _training.CancelAsync(id, User.GetUserId());
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? "Your training booking was cancelled."
                : result.Error;
            return RedirectToAction("Index", "Bookings");
        }
    }
}
