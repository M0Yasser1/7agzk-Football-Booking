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
    [Route("Admin/Training")]
    public class AdminTrainingController : Controller
    {
        private readonly AppDbContext _db;
        private readonly TrainingService _training;

        public AdminTrainingController(AppDbContext db, TrainingService training)
        {
            _db = db;
            _training = training;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index(string show = "upcoming")
        {
            await _training.ExpirePendingAsync();
            var now = DateTime.Now;
            var query = _db.TrainingSessions.AsNoTracking().Include(s => s.Coach).Include(s => s.field).AsQueryable();
            query = show == "past"
                ? query.Where(s => s.StartTime <= now).OrderByDescending(s => s.StartTime)
                : query.Where(s => s.StartTime > now).OrderBy(s => s.StartTime);

            var rows = await query
                .Select(s => new AdminTrainingRowViewModel
                {
                    Session = s,
                    Booked = s.trainingBookings.Count(b => b.Status != BookingStatuses.Cancelled),
                    Paid = s.trainingBookings.Count(b => b.Status == BookingStatuses.Paid)
                })
                .Take(300)
                .ToListAsync();

            return View(new AdminTrainingPageViewModel { Show = show == "past" ? "past" : "upcoming", Sessions = rows });
        }

        [HttpGet("Create")]
        public async Task<IActionResult> Create(int? coachId)
        {
            var page = await BuildPageAsync(new TrainingSessionFormViewModel
            {
                CoachId = coachId,
                Date = DateOnly.FromDateTime(DateTime.Now).AddDays(1),
                StartTime = new TimeOnly(17, 0)
            });
            return View("Form", page);
        }

        [HttpPost("Create")]
        public async Task<IActionResult> Create([Bind(Prefix = "Form")] TrainingSessionFormViewModel form)
        {
            if (ModelState.IsValid)
            {
                var result = await _training.CreateSessionAsync(form);
                if (result.Succeeded)
                {
                    TempData["Success"] = "Training session created. Customers can book it from the home page.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, result.Error!);
            }
            return View("Form", await BuildPageAsync(form));
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var s = await _db.TrainingSessions.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (s == null) return NotFound();

            var form = new TrainingSessionFormViewModel
            {
                Id = s.Id,
                CoachId = s.CoachId,
                FieldId = s.FieldId,
                Date = DateOnly.FromDateTime(s.StartTime),
                StartTime = TimeOnly.FromDateTime(s.StartTime),
                DurationMinutes = (int)(s.EndTime - s.StartTime).TotalMinutes,
                MaxPlayer = s.MaxPlayer
            };
            return View("Form", await BuildPageAsync(form, s.price));
        }

        [HttpPost("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, [Bind(Prefix = "Form")] TrainingSessionFormViewModel form)
        {
            form.Id = id;
            if (ModelState.IsValid)
            {
                var result = await _training.UpdateSessionAsync(id, form);
                if (result.Succeeded)
                {
                    TempData["Success"] = "Training session updated.";
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, result.Error!);
            }
            return View("Form", await BuildPageAsync(form));
        }

        [HttpPost("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _training.DeleteSessionAsync(id);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? "Training session deleted." : result.Error;
            return RedirectToAction(nameof(Index));
        }

        // ---- participants

        [HttpPost("Bookings/{bookingId:int}/MarkPaid")]
        public async Task<IActionResult> MarkPaid(int bookingId, int sessionId)
        {
            var result = await _training.PayAsync(bookingId, userId: null, PaymentMethods.CashAtClub);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? $"Training booking #{bookingId} marked as Paid." : result.Error;
            return RedirectToAction(nameof(Edit), new { id = sessionId });
        }

        [HttpPost("Bookings/{bookingId:int}/Cancel")]
        public async Task<IActionResult> CancelBooking(int bookingId, int sessionId)
        {
            var result = await _training.CancelAsync(bookingId, userId: null);
            TempData[result.Succeeded ? "Success" : "Error"] = result.Succeeded ? $"Training booking #{bookingId} cancelled. The place is free again." : result.Error;
            return RedirectToAction(nameof(Edit), new { id = sessionId });
        }

        private async Task<AdminTrainingFormPageViewModel> BuildPageAsync(TrainingSessionFormViewModel form, double? price = null)
        {
            var coaches = await _db.Coaches.AsNoTracking().OrderBy(c => c.FullName).ToListAsync();
            return new AdminTrainingFormPageViewModel
            {
                Form = form,
                Coaches = coaches,
                Fields = await _db.Fields.AsNoTracking().OrderBy(f => f.Name).ToListAsync(),
                Participants = form.Id > 0 ? await _training.GetSessionBookingsAsync(form.Id) : new(),
                Price = price ?? coaches.FirstOrDefault(c => c.Id == form.CoachId)?.Price
            };
        }
    }
}
