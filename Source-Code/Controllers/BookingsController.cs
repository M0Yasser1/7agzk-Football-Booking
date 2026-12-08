using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Project_MVC.Models;
using Project_MVC.Services;
using Project_MVC.ViewModels;

namespace Project_MVC.Controllers
{
    [Authorize(Roles = Roles.Customer)]
    public class BookingsController : Controller
    {
        private readonly BookingService _bookings;
        private readonly TrainingService _training;

        public BookingsController(BookingService bookings, TrainingService training)
        {
            _bookings = bookings;
            _training = training;
        }

        // GET /Bookings  — field and training booking history and status
        public async Task<IActionResult> Index() =>
            View(new MyBookingsViewModel
            {
                FieldBookings = await _bookings.GetUserBookingsAsync(User.GetUserId()),
                TrainingBookings = await _training.GetUserBookingsAsync(User.GetUserId())
            });

        // POST /Bookings/Create  — from the field booking page
        [HttpPost]
        public async Task<IActionResult> Create(CreateBookingInput input)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = "Please select at least one available hour.";
                return RedirectToAction("Book", "Fields", new { id = input.FieldId, date = input.Date.ToString("yyyy-MM-dd") });
            }

            var result = await _bookings.CreateBookingAsync(User.GetUserId(), input.FieldId, input.Date, input.SlotIds);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction("Book", "Fields", new { id = input.FieldId, date = input.Date.ToString("yyyy-MM-dd") });
            }

            return RedirectToAction(nameof(Payment), new { id = result.Id });
        }

        // GET /Bookings/Payment/12
        public async Task<IActionResult> Payment(int id)
        {
            await _bookings.ExpirePendingBookingsAsync();
            var summary = await _bookings.GetSummaryAsync(id, User.GetUserId());
            if (summary == null) return NotFound();

            if (summary.Status != BookingStatuses.Pending)
            {
                if (summary.Status == BookingStatuses.Cancelled)
                    TempData["Error"] = "This booking was cancelled because it was not paid within the time limit.";
                return RedirectToAction(nameof(Index));
            }

            return View(new PaymentPageViewModel
            {
                Booking = summary,
                PricePerHour = summary.Hours == 0 ? 0 : summary.Total / summary.Hours
            });
        }

        // POST /Bookings/Pay/12  — PayPal is the only payment method (simulated: no real gateway is called)
        [HttpPost]
        public async Task<IActionResult> Pay(int id)
        {
            var result = await _bookings.PayAsync(id, User.GetUserId(), PaymentMethods.PayPal);
            if (!result.Succeeded)
            {
                TempData["Error"] = result.Error;
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = "Payment confirmed with PayPal. Your booking is now Paid — see you on the pitch!";
            return RedirectToAction(nameof(Index));
        }

        // POST /Bookings/Cancel/12  — customers can cancel bookings that are still Pending
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var result = await _bookings.CancelAsync(id, User.GetUserId());
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded
                ? "Your booking was cancelled and the hours are available again."
                : result.Error;
            return RedirectToAction(nameof(Index));
        }
    }
}
