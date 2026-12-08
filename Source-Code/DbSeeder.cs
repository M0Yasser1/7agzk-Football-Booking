using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Project_MVC.Models;
using Project_MVC.Services;

namespace Project_MVC.Data
{
    /// <summary>
    /// Applies pending migrations and inserts the starting data the first time the app runs:
    /// the admin account (from appsettings "SeedAdmin"), the club's three fields, three coaches,
    /// one week of evening time slots and three upcoming training sessions. Nothing is inserted into
    /// tables that already have rows. After an upgrade it also fills the new Price columns once.
    /// </summary>
    public static class DbSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;
            var db = sp.GetRequiredService<AppDbContext>();
            var config = sp.GetRequiredService<IConfiguration>();
            var hasher = sp.GetRequiredService<IPasswordHasher<User>>();
            var pricing = sp.GetRequiredService<FieldPricingService>();
            var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

            await db.Database.MigrateAsync();

            // ---- admin account
            if (!await db.Users.AnyAsync(u => u.Role == Roles.Admin))
            {
                var section = config.GetSection("SeedAdmin");
                var email = section["Email"];
                var password = section["Password"];
                if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                {
                    logger.LogWarning("No admin account exists and SeedAdmin is not configured in appsettings.json.");
                }
                else
                {
                    var admin = new User
                    {
                        Name = section["Name"] ?? "Club Admin",
                        Email = email.Trim().ToLowerInvariant(),
                        Phone = section["Phone"] ?? "01000000000",
                        Role = Roles.Admin,
                        CreatedAt = DateOnly.FromDateTime(DateTime.Now)
                    };
                    admin.PasswordHash = hasher.HashPassword(admin, password);
                    db.Users.Add(admin);
                    await db.SaveChangesAsync();
                    logger.LogInformation("Seeded admin account {Email}.", admin.Email);
                }
            }

            // ---- fields (one per type, as in the design)
            if (!await db.Fields.AnyAsync())
            {
                db.Fields.AddRange(
                    new Field
                    {
                        Name = "5-a-side Pitch",
                        Type = FieldTypes.FiveASide,
                        Price = pricing.GetDefaultPrice(FieldTypes.FiveASide),
                        Description = "Compact artificial-turf pitch for fast, small-sided games. Floodlit for evening matches.",
                        Status = FieldStatuses.Active,
                        FieldImage = "/images/fields/pitch-5.svg"
                    },
                    new Field
                    {
                        Name = "7-a-side Pitch",
                        Type = FieldTypes.SevenASide,
                        Price = pricing.GetDefaultPrice(FieldTypes.SevenASide),
                        Description = "Mid-size pitch with premium turf, ideal for friends' leagues and weekly matches.",
                        Status = FieldStatuses.Active,
                        FieldImage = "/images/fields/pitch-7.svg"
                    },
                    new Field
                    {
                        Name = "11-a-side Pitch",
                        Type = FieldTypes.ElevenASide,
                        Price = pricing.GetDefaultPrice(FieldTypes.ElevenASide),
                        Description = "Full-size pitch with stands and changing rooms for full team matches and tournaments.",
                        Status = FieldStatuses.Active,
                        FieldImage = "/images/fields/pitch-11.svg"
                    });
                await db.SaveChangesAsync();
            }

            // ---- upgrade: fields created before the Price column existed get their type's default price once
            foreach (var field in await db.Fields.Where(f => f.Price <= 0).ToListAsync())
            {
                field.Price = pricing.GetDefaultPrice(field.Type);
                await db.SaveChangesAsync();
                await db.TimeSlots.Where(t => t.FieldId == field.Id && t.BookingId == null)
                    .ExecuteUpdateAsync(u => u.SetProperty(t => t.price, field.Price));
            }

            // ---- coaches shown on the home page (managed from Admin → Coaches)
            var defaultCoachPrice = config.GetValue("DefaultCoachPrice", 150d);
            var starterCoaches = new[]
            {
                new Coach { FullName = "Captain Ahmed Samir", Email = "ahmed.samir@7agzk.local", Phone = "01001234567", CoachImage = "/images/coaches/coach-1.svg",
                    Experience = "Former league midfielder with 10 years of youth coaching. Focus: passing, control and match intelligence." },
                new Coach { FullName = "Captain Mohamed Adel", Email = "mohamed.adel@7agzk.local", Phone = "01101234567", CoachImage = "/images/coaches/coach-2.svg",
                    Experience = "CAF C licensed coach. Fitness, speed and agility sessions for teens and adults." },
                new Coach { FullName = "Captain Youssef Hany", Email = "youssef.hany@7agzk.local", Phone = "01201234567", CoachImage = "/images/coaches/coach-3.svg",
                    Experience = "Goalkeeping specialist with 8 years of experience training academy keepers." }
            };
            if (!await db.Coaches.AnyAsync())
            {
                foreach (var c in starterCoaches) c.Price = defaultCoachPrice;
                db.Coaches.AddRange(starterCoaches);
                await db.SaveChangesAsync();
            }

            // ---- upgrade: give the starter coaches their photo and every coach a price, if missing
            foreach (var coach in await db.Coaches.Where(c => c.Price <= 0 || c.CoachImage == null).ToListAsync())
            {
                if (coach.Price <= 0) coach.Price = defaultCoachPrice;
                coach.CoachImage ??= starterCoaches.FirstOrDefault(s => s.Email == coach.Email)?.CoachImage;
            }
            await db.SaveChangesAsync();

            // ---- one week of evening slots (4 PM – 12 AM) so the booking page works on first run
            if (!await db.TimeSlots.AnyAsync())
            {
                var today = DateOnly.FromDateTime(DateTime.Now);
                var now = DateTime.Now;
                foreach (var field in await db.Fields.ToListAsync())
                {
                    var price = field.Price;
                    for (var day = 0; day < 7; day++)
                    {
                        var date = today.AddDays(day);
                        for (var hour = 16; hour < 24; hour++)
                        {
                            var start = new TimeOnly(hour, 0);
                            if (SlotTime.Start(date, start) <= now) continue;
                            db.TimeSlots.Add(new TimeSlot
                            {
                                FieldId = field.Id,
                                Date = date,
                                StartTime = start,
                                EndTime = new TimeOnly((hour + 1) % 24, 0),
                                price = price,
                                Status = SlotStatuses.Available
                            });
                        }
                    }
                }
                await db.SaveChangesAsync();
            }

            // ---- a few upcoming morning group sessions so the Training section works on first run
            if (!await db.TrainingSessions.AnyAsync())
            {
                var coaches = await db.Coaches.OrderBy(c => c.Id).Take(3).ToListAsync();
                var fields = await db.Fields.OrderBy(f => f.Id).ToListAsync();
                if (coaches.Count > 0 && fields.Count > 0)
                {
                    var today = DateOnly.FromDateTime(DateTime.Now);
                    for (var i = 0; i < coaches.Count; i++)
                    {
                        var field = fields[i % fields.Count];
                        var start = today.AddDays(1 + i).ToDateTime(new TimeOnly(10, 0));
                        var end = start.AddMinutes(90);
                        var date = DateOnly.FromDateTime(start);
                        var clash = await db.TimeSlots.AnyAsync(t => t.FieldId == field.Id && t.Date == date && t.BookingId != null
                                                                     && t.StartTime < TimeOnly.FromDateTime(end) && t.EndTime > TimeOnly.FromDateTime(start));
                        if (clash) continue;
                        db.TrainingSessions.Add(new TrainingSession
                        {
                            CoachId = coaches[i].Id,
                            FieldId = field.Id,
                            StartTime = start,
                            EndTime = end,
                            MaxPlayer = 12,
                            price = coaches[i].Price
                        });
                    }
                    await db.SaveChangesAsync();
                }
            }
        }
    }
}
