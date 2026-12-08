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
    [Route("Admin/Coaches")]
    public class AdminCoachesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly ImageStorageService _images;
        private readonly TrainingService _training;
        private readonly IConfiguration _config;

        public AdminCoachesController(AppDbContext db, ImageStorageService images, TrainingService training, IConfiguration config)
        {
            _db = db;
            _images = images;
            _training = training;
            _config = config;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var now = DateTime.Now;
            var rows = await _db.Coaches.AsNoTracking()
                .OrderBy(c => c.FullName)
                .Select(c => new AdminCoachRowViewModel
                {
                    Coach = c,
                    UpcomingSessions = c.trainingsessions.Count(s => s.StartTime > now),
                    TotalSessions = c.trainingsessions.Count
                })
                .ToListAsync();
            return View(rows);
        }

        [HttpGet("Create")]
        public IActionResult Create() =>
            View("Form", new CoachFormViewModel { Price = _config.GetValue("DefaultCoachPrice", 150d) });

        [HttpPost("Create")]
        public async Task<IActionResult> Create(CoachFormViewModel model)
        {
            await ValidateAsync(model, excludeId: null);
            if (!ModelState.IsValid) return View("Form", model);

            var coach = new Coach
            {
                FullName = model.FullName.Trim(),
                Email = model.Email.Trim().ToLowerInvariant(),
                Phone = model.Phone.Trim(),
                Experience = model.Experience.Trim(),
                Price = Math.Round(model.Price!.Value, 2),
                CoachImage = model.Image != null ? await _images.SaveAsync(model.Image, "coaches") : null
            };
            _db.Coaches.Add(coach);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Coach \"{coach.FullName}\" was added. You can now create training sessions for this coach.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id)
        {
            var c = await _db.Coaches.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (c == null) return NotFound();
            return View("Form", new CoachFormViewModel
            {
                Id = c.Id,
                FullName = c.FullName,
                Email = c.Email,
                Phone = c.Phone,
                Experience = c.Experience,
                Price = c.Price,
                ExistingImage = c.CoachImage
            });
        }

        [HttpPost("Edit/{id:int}")]
        public async Task<IActionResult> Edit(int id, CoachFormViewModel model)
        {
            var coach = await _db.Coaches.FirstOrDefaultAsync(x => x.Id == id);
            if (coach == null) return NotFound();

            model.Id = id;
            model.ExistingImage = coach.CoachImage;
            await ValidateAsync(model, excludeId: id);
            if (!ModelState.IsValid) return View("Form", model);

            var newPrice = Math.Round(model.Price!.Value, 2);
            var priceChanged = Math.Abs(coach.Price - newPrice) > 0.001;

            coach.FullName = model.FullName.Trim();
            coach.Email = model.Email.Trim().ToLowerInvariant();
            coach.Phone = model.Phone.Trim();
            coach.Experience = model.Experience.Trim();
            coach.Price = newPrice;

            if (model.Image != null)
            {
                _images.Delete(coach.CoachImage);
                coach.CoachImage = await _images.SaveAsync(model.Image, "coaches");
            }
            else if (model.RemoveImage)
            {
                _images.Delete(coach.CoachImage);
                coach.CoachImage = null;
            }

            await _db.SaveChangesAsync();

            var updatedSessions = priceChanged ? await _training.ApplyCoachPriceAsync(coach.Id, coach.Price) : 0;
            TempData["Success"] = priceChanged
                ? $"Coach \"{coach.FullName}\" was updated. New price: {coach.Price:N0} EGP per session ({updatedSessions} upcoming session(s) updated)."
                : $"Coach \"{coach.FullName}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("Delete/{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var coach = await _db.Coaches.FirstOrDefaultAsync(x => x.Id == id);
            if (coach == null) return NotFound();

            if (await _db.TrainingSessions.AnyAsync(s => s.CoachId == id))
            {
                TempData["Error"] = $"\"{coach.FullName}\" has training sessions and cannot be deleted. Delete or reassign the sessions first.";
                return RedirectToAction(nameof(Index));
            }

            _db.Coaches.Remove(coach);
            await _db.SaveChangesAsync();
            _images.Delete(coach.CoachImage);

            TempData["Success"] = $"Coach \"{coach.FullName}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateAsync(CoachFormViewModel model, int? excludeId)
        {
            if (model.Image != null && _images.Validate(model.Image) is { } error)
                ModelState.AddModelError(nameof(model.Image), error);

            var email = model.Email?.Trim().ToLowerInvariant();
            if (!string.IsNullOrEmpty(email) && await _db.Coaches.AnyAsync(c => c.Email == email && c.Id != (excludeId ?? 0)))
                ModelState.AddModelError(nameof(model.Email), "Another coach already uses this email.");
        }
    }
}
