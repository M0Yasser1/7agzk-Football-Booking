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
    [Route("Admin/TimeSlots")]
    public class AdminTimeSlotsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly TimeSlotService _slots;

        public AdminTimeSlotsController(AppDbContext db, TimeSlotService slots)
        {
            _db = db;
            _slots = slots;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(int? fieldId, DateOnly? date)
        {
            var fields = await _db.Fields.AsNoTracking().OrderBy(f => f.Name).ToListAsync();
            var today = DateOnly.FromDateTime(DateTime.Now);
            var selectedField = fields.FirstOrDefault(f => f.Id == fieldId) ?? fields.FirstOrDefault();
            var selectedDate = date ?? today;

            var model = new AdminSlotsPageViewModel
            {
                Fields = fields,
                FieldId = selectedField?.Id,
                Date = selectedDate,
                PricePerHour = selectedField?.Price,
                Slots = selectedField == null ? new() : await _slots.GetDaySlotsAsync(selectedField.Id, selectedDate),
                Generate = new SlotGenerateViewModel
                {
                    FieldId = selectedField?.Id ?? 0,
                    FromDate = selectedDate < today ? today : selectedDate,
                    ToDate = (selectedDate < today ? today : selectedDate).AddDays(6)
                }
            };
            return View(model);
        }

        [HttpPost("Generate")]
        public async Task<IActionResult> Generate([Bind(Prefix = "Generate")] SlotGenerateViewModel input)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            }
            else
            {
                var (created, skipped, error) = await _slots.GenerateAsync(input);
                TempData[error == null ? "Success" : "Error"] = error
                    ?? $"{created} slot(s) created. {skipped} hour(s) skipped (already exist, in the past or overlap a training session).";
            }
            return RedirectToAction(nameof(Index), new { fieldId = input.FieldId, date = input.FromDate.ToString("yyyy-MM-dd") });
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create(int fieldId, DateOnly? date)
        {
            await LoadFieldsAsync();
            return View("Form", new SlotFormViewModel
            {
                FieldId = fieldId,
                Date = date ?? DateOnly.FromDateTime(DateTime.Now),
                StartTime = new TimeOnly(18, 0),
                EndTime = new TimeOnly(19, 0)
            });
        }

        [HttpPost("Create")]
        public async Task<IActionResult> Create(SlotFormViewModel model)
        {
            if (ModelState.IsValid)
            {
                var result = await _slots.CreateAsync(model);
                if (result.Succeeded)
                {
                    TempData["Success"] = "Time slot added.";
                    return RedirectToAction(nameof(Index), new { fieldId = model.FieldId, date = model.Date.ToString("yyyy-MM-dd") });
                }
                ModelState.AddModelError(string.Empty, result.Error!);
            }
            await LoadFieldsAsync();
            return View("Form", model);
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var slot = await _db.TimeSlots.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
            if (slot == null) return NotFound();
            if (slot.BookingId != null)
            {
                TempData["Error"] = "This slot belongs to a booking and cannot be edited.";
                return RedirectToAction(nameof(Index), new { fieldId = slot.FieldId, date = slot.Date.ToString("yyyy-MM-dd") });
            }

            await LoadFieldsAsync();
            return View("Form", new SlotFormViewModel
            {
                Id = slot.Id,
                FieldId = slot.FieldId,
                Date = slot.Date,
                StartTime = slot.StartTime,
                EndTime = slot.EndTime,
                Status = slot.Status
            });
        }

        [HttpPost("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, SlotFormViewModel model)
        {
            model.Id = id;
            if (ModelState.IsValid)
            {
                var result = await _slots.UpdateAsync(model);
                if (result.Succeeded)
                {
                    TempData["Success"] = "Time slot updated.";
                    return RedirectToAction(nameof(Index), new { fieldId = model.FieldId, date = model.Date.ToString("yyyy-MM-dd") });
                }
                ModelState.AddModelError(string.Empty, result.Error!);
            }
            await LoadFieldsAsync();
            return View("Form", model);
        }

        [HttpPost("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id, int fieldId, DateOnly date)
        {
            var result = await _slots.DeleteAsync(id);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Time slot deleted." : result.Error;
            return RedirectToAction(nameof(Index), new { fieldId, date = date.ToString("yyyy-MM-dd") });
        }

        private async Task LoadFieldsAsync() =>
            ViewBag.Fields = await _db.Fields.AsNoTracking().OrderBy(f => f.Name).ToListAsync();
    }
}
