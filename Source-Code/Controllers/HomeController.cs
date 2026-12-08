using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Project_MVC.Data;
using Project_MVC.Models;
using Project_MVC.Services;
using Project_MVC.ViewModels;

namespace Project_MVC.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _db;
        private readonly TrainingService _training;

        public HomeController(AppDbContext db, TrainingService training)
        {
            _db = db;
            _training = training;
        }

        public async Task<IActionResult> Index()
        {
            var fields = await _db.Fields.AsNoTracking()
                .Where(f => f.Status == FieldStatuses.Active)
                .ToListAsync();

            var model = new HomeViewModel
            {
                Fields = fields
                    .OrderBy(f => Array.IndexOf(FieldTypes.All, f.Type)).ThenBy(f => f.Name)
                    .Select(f => new FieldCardViewModel { Field = f, PricePerHour = f.Price })
                    .ToList(),
                Coaches = await _db.Coaches.AsNoTracking().OrderBy(c => c.Id).ToListAsync(),
                UpcomingSessionsByCoach = await _training.GetUpcomingCountsByCoachAsync()
            };
            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error() =>
            View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

        [Route("Home/StatusCode/{code:int}")]
        public IActionResult StatusCodePage(int code) =>
            View("Error", new ErrorViewModel { StatusCode = code });
    }
}
