using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_MVC.Data;
using Project_MVC.Models;
using Project_MVC.Services;
using Project_MVC.ViewModels;

namespace Project_MVC.Controllers
{
    public class FieldsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly BookingService _bookings;

        public FieldsController(AppDbContext db, BookingService bookings)
        {
            _db = db;
            _bookings = bookings;
        }

        // GET /Fields
        public async Task<IActionResult> Index()
        {
            var fields = await _db.Fields.AsNoTracking().ToListAsync();
            var model = fields
                .OrderBy(f => f.Status != FieldStatuses.Active)
                .ThenBy(f => Array.IndexOf(FieldTypes.All, f.Type))
                .ThenBy(f => f.Name)
                .Select(f => new FieldCardViewModel { Field = f, PricePerHour = f.Price })
                .ToList();
            return View(model);
        }

        // GET /Fields/Book/5?date=2026-12-01
        public async Task<IActionResult> Book(int id, DateOnly? date)
        {
            var field = await _db.Fields.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id);
            if (field == null) return NotFound();

            var min = _bookings.Today;
            var max = _bookings.LastBookableDate;
            var selected = date is { } d && d >= min && d <= max ? d : min;

            return View(new FieldBookingViewModel
            {
                Field = field,
                PricePerHour = field.Price,
                SelectedDate = selected,
                MinDate = min,
                MaxDate = max,
                PaymentTimeoutMinutes = _bookings.Options.PaymentTimeoutMinutes,
                Slots = await _bookings.GetSlotsAsync(field.Id, selected)
            });
        }

        // GET /Fields/Slots?fieldId=5&date=2026-12-01  (JSON for the booking page)
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Slots(int fieldId, DateOnly date)
        {
            if (!await _db.Fields.AnyAsync(f => f.Id == fieldId)) return NotFound();
            return Json(await _bookings.GetSlotsAsync(fieldId, date));
        }
    }
}
