using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_MVC.Models;
using Project_MVC.Services;
using Project_MVC.ViewModels;

namespace Project_MVC.Controllers
{
    [Authorize(Roles = Roles.Admin)]
    [Route("Admin/Bookings")]
    public class AdminBookingsController : Controller
    {
        private readonly BookingService _bookings;

        public AdminBookingsController(BookingService bookings) => _bookings = bookings;

        [HttpGet("")]
        public async Task<IActionResult> Index(string? status, DateOnly? date, string? search)
        {
            await _bookings.ExpirePendingBookingsAsync();

            var query = _bookings.BookingsWithDetails();
            if (!string.IsNullOrEmpty(status))
                query = query.Where(b => b.Status == status);
            if (date != null)
                query = query.Where(b => b.timeslots.Any(t => t.Date == date));
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                query = query.Where(b => b.user.Name.Contains(term) || b.user.Email.Contains(term)
                                         || b.user.Phone.Contains(term)
                                         || (b.payment != null && b.payment.TransactionRef.Contains(term)));
            }

            var list = await query.OrderByDescending(b => b.CreatedAt).Take(300).ToListAsync();

            return View(new AdminBookingsPageViewModel
            {
                Bookings = list.Select(_bookings.ToSummary).ToList(),
                Status = status,
                Date = date,
                Search = search
            });
        }

        // Confirms a Pending booking that the customer paid at the club.
        [HttpPost("MarkPaid/{id:int}")]
        public async Task<IActionResult> MarkPaid(int id)
        {
            var result = await _bookings.PayAsync(id, userId: null, method: PaymentMethods.CashAtClub);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? $"Booking #{id} marked as Paid."
                : result.Error;
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Cancel/{id:int}")]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await _bookings.CancelAsync(id, userId: null);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? $"Booking #{id} cancelled. Its hours are available again."
                : result.Error;
            return RedirectToAction(nameof(Index));
        }
    }
}
