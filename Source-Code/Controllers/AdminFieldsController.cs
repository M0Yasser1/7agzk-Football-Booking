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
    [Route("Admin/Fields")]
    public class AdminFieldsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly FieldPricingService _pricing;
        private readonly ImageStorageService _images;
        private readonly TimeSlotService _slots;

        public AdminFieldsController(AppDbContext db, FieldPricingService pricing,
            ImageStorageService images, TimeSlotService slots)
        {
            _db = db;
            _pricing = pricing;
            _images = images;
            _slots = slots;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var today = DateOnly.FromDateTime(DateTime.Now);
            var rows = await _db.Fields.AsNoTracking()
                .Select(f => new
                {
                    Field = f,
                    Upcoming = f.timeSlots.Count(t => t.Date >= today && t.BookingId == null && t.Status == SlotStatuses.Available),
                    Active = f.timeSlots.Where(t => t.BookingId != null && t.Date >= today).Select(t => t.BookingId).Distinct().Count()
                })
                .ToListAsync();

            return View(rows
                .OrderBy(r => Array.IndexOf(FieldTypes.All, r.Field.Type)).ThenBy(r => r.Field.Name)
                .Select(r => new AdminFieldRowViewModel
                {
                    Field = r.Field,
                    PricePerHour = r.Field.Price,
                    UpcomingAvailableSlots = r.Upcoming,
                    ActiveBookings = r.Active
                }).ToList());
        }

        [HttpGet("Create")]
        public IActionResult Create()
        {
            ViewBag.Prices = _pricing.Defaults;
            return View("Form", new FieldFormViewModel { Price = _pricing.GetDefaultPrice(FieldTypes.FiveASide) });
        }

        [HttpPost("Create")]
        public async Task<IActionResult> Create(FieldFormViewModel model)
        {
            Validate(model);
            if (!ModelState.IsValid)
            {
                ViewBag.Prices = _pricing.Defaults;
                return View("Form", model);
            }

            var field = new Field
            {
                Name = model.Name.Trim(),
                Type = model.Type,
                Price = Math.Round(model.Price!.Value, 2),
                Description = model.Description.Trim(),
                Status = model.Status,
                FieldImage = model.Image != null ? await _images.SaveAsync(model.Image, "fields") : null
            };
            _db.Fields.Add(field);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Field \"{field.Name}\" was added. Next, generate its time slots.";
            return RedirectToAction("Index", "AdminTimeSlots", new { fieldId = field.Id });
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var field = await _db.Fields.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id);
            if (field == null) return NotFound();

            ViewBag.Prices = _pricing.Defaults;
            return View("Form", new FieldFormViewModel
            {
                Id = field.Id,
                Name = field.Name,
                Type = field.Type,
                Price = field.Price,
                Description = field.Description,
                Status = field.Status,
                ExistingImage = field.FieldImage
            });
        }

        [HttpPost("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, FieldFormViewModel model)
        {
            var field = await _db.Fields.FirstOrDefaultAsync(f => f.Id == id);
            if (field == null) return NotFound();

            model.Id = id;
            model.ExistingImage = field.FieldImage;
            Validate(model);
            if (!ModelState.IsValid)
            {
                ViewBag.Prices = _pricing.Defaults;
                return View("Form", model);
            }

            var newPrice = Math.Round(model.Price!.Value, 2);
            var priceChanged = Math.Abs(field.Price - newPrice) > 0.001;
            field.Name = model.Name.Trim();
            field.Type = model.Type;
            field.Price = newPrice;
            field.Description = model.Description.Trim();
            field.Status = model.Status;

            if (model.Image != null)
            {
                _images.Delete(field.FieldImage);
                field.FieldImage = await _images.SaveAsync(model.Image, "fields");
            }
            else if (model.RemoveImage)
            {
                _images.Delete(field.FieldImage);
                field.FieldImage = null;
            }

            await _db.SaveChangesAsync();
            if (priceChanged) await _slots.RepriceFreeSlotsAsync(field.Id, field.Price);

            TempData["Success"] = priceChanged
                ? $"Field \"{field.Name}\" was updated. New price: {field.Price:N0} EGP / hour."
                : $"Field \"{field.Name}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var field = await _db.Fields.FirstOrDefaultAsync(f => f.Id == id);
            if (field == null) return NotFound();

            var hasBookings = await _db.TimeSlots.AnyAsync(t => t.FieldId == id && t.BookingId != null);
            var hasTraining = await _db.TrainingSessions.AnyAsync(s => s.FieldId == id);
            if (hasBookings || hasTraining)
            {
                TempData["Error"] = $"\"{field.Name}\" has bookings or training sessions and cannot be deleted. " +
                                    "Set its status to Maintenance instead.";
                return RedirectToAction(nameof(Index));
            }

            await using var tx = await _db.Database.BeginTransactionAsync();
            await _db.TimeSlots.Where(t => t.FieldId == id).ExecuteDeleteAsync();
            _db.Fields.Remove(field);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();

            _images.Delete(field.FieldImage);
            TempData["Success"] = $"Field \"{field.Name}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        private void Validate(FieldFormViewModel model)
        {
            if (!FieldTypes.All.Contains(model.Type))
                ModelState.AddModelError(nameof(model.Type), "Choose 5-a-side, 7-a-side or 11-a-side.");
            if (!FieldStatuses.All.Contains(model.Status))
                ModelState.AddModelError(nameof(model.Status), "Choose a valid status.");
            if (model.Image != null && _images.Validate(model.Image) is { } error)
                ModelState.AddModelError(nameof(model.Image), error);
        }
    }
}
