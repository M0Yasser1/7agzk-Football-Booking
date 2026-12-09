# 7agzk — Football Pitch Booking System

A web application for one football club. Customers see the free hours of each pitch, book one or more hours,
pay, and follow their bookings. They can also book a place in group training sessions with the club's coaches.
The club admin manages pitches, prices, opening hours, coaches, training sessions and bookings from a dashboard.

Built with **C# · ASP.NET Core MVC (.NET 8) · Entity Framework Core 8 · SQL Server · Razor · HTML/CSS/JavaScript**.

![Home page](screenshots/home_hero.jpg)

---

## Table of contents

1. [Main features](#main-features)
2. [Technologies used](#technologies-used)
3. [Project structure](#project-structure)
4. [Prerequisites](#prerequisites)
5. [Installation](#installation)
6. [Configuration](#configuration)
7. [Database setup and migrations](#database-setup-and-migrations)
8. [Running the project](#running-the-project)
9. [Accessing the application](#accessing-the-application)
10. [API information](#api-information)
11. [Screenshots](#screenshots)
12. [Notes and limitations](#notes-and-limitations)

---

## Main features

### For customers
- **Register, log in, log out** (email + password, optional *Remember me*).
- **Home page** with the pitches and their hourly price, the coaches with their price per session, and *How To Book* steps.
  The navigation links *Home, Fields, Training, How To Book* scroll to these sections.
- **Field booking page** (`/Fields/Book/{id}`): choose a date (today up to 30 days ahead) and tap **any available hours**,
  with gaps allowed. The total price updates live.
- **Booking status**: a new booking is **Pending** and holds its hours for **15 minutes**. It becomes **Paid** after payment,
  or **Cancelled** if the customer cancels it, the admin cancels it, or the time limit passes (automatic).
- **Payment with PayPal**: the only payment option on the website. *It is simulated* (see [Notes](#notes-and-limitations)).
- **Training Sessions page** (`/Training`): upcoming group sessions with coach, date, time, field, price and places left;
  filter by coach; book one place; pay with PayPal.
- **My bookings** (`/Bookings`): field and training bookings with status, time ranges, amount and payment reference.

### For the admin (`/Admin`)
- **Dashboard**: total revenue (fields + training), this month, last 7 days, by field and by coach; booking counts;
  latest bookings; current field and coach prices.
- **Fields**: add / edit / delete; type (5-a-side, 7-a-side, 11-a-side), **price per hour**, status (Active / Maintenance), image upload.
- **Time slots**: generate one-hour slots for a date range; add, edit, close or delete single slots.
- **Bookings**: filter and search; *Mark paid* (cash at club); *Cancel* (a paid payment becomes *Refunded*).
- **Coaches**: add / edit / delete; photo; **price per player per session**.
- **Training sessions**: create / edit / delete (coach, field, date, start, duration, max players); see players; mark paid or cancel a place.

### Rules enforced by the server
- No double booking, even for simultaneous requests (one conditional `UPDATE` in a transaction).
- A training session never goes over its maximum players (row lock on the session).
- Field bookings and training sessions never overlap on the same field; a coach cannot be in two sessions at once.
- Unpaid bookings are cancelled automatically by a background job (every 30 seconds).
- Anti-forgery token on every form, role-based authorization, hashed passwords, server-side validation.

## Technologies used

| Area | Technology |
|---|---|
| Language / runtime | C#, **.NET 8** (`net8.0`, `RollForward=Major` so it also runs on newer runtimes) |
| Web framework | **ASP.NET Core MVC** with Razor views |
| Data access | **Entity Framework Core 8.0.11** (SqlServer, Design, Tools packages), code-first migrations |
| Database | **Microsoft SQL Server** |
| Front end | HTML5, custom CSS (`site.css`, `admin.css`), plain JavaScript (`site.js`, `booking.js`, `admin.js`) — no Bootstrap, no JS framework |
| Security | Cookie authentication with roles, ASP.NET Core `PasswordHasher` (PBKDF2), global anti-forgery validation |
| Background work | ASP.NET Core `BackgroundService` (`PendingBookingCleanupService`) |
| Font | Poppins (Google Fonts) |

## Project structure

```
Project_MVC/
├── Controllers/        Home, Fields, Bookings, Training, Account,
│                       AdminDashboard, AdminFields, AdminTimeSlots, AdminBookings, AdminCoaches, AdminTraining
├── Models/             User, Field, TimeSlot, Booking, Payment, Coach, TrainingSession, TrainingBooking,
│                       PaymentTraining, AppConstants (roles, statuses, field types, payment methods)
├── ViewModels/         page and form models
├── Services/           BookingService, TrainingService, TimeSlotService, FieldPricingService,
│                       ImageStorageService, PendingBookingCleanupService, options classes
├── Data/               AppDbContext, DbSeeder, Migrations/ (InitialCreate, AddFieldAndCoachPrices)
├── Database/           CreateDatabase.sql (idempotent script generated from the migrations)
├── Views/              Razor views: Home, Fields, Training, Bookings, Account, Admin…, Shared (layouts, partials)
├── wwwroot/            css/, js/, images/ (fields/, coaches/, hero-pitch.jpg; uploads go to images/uploads/)
├── Properties/         launchSettings.json
├── .vscode/            launch.json, tasks.json (F5 in VS Code)
├── Program.cs          services, authentication and the request pipeline
├── appsettings.json    configuration
└── Project_MVC.csproj
```

## Prerequisites

- **.NET SDK 8.0 or newer** — check with `dotnet --list-sdks` (download: https://dotnet.microsoft.com/download)
- **Microsoft SQL Server** — SQL Server Express / Developer, LocalDB, or SQL Server in Docker
- **VS Code** with the **C# Dev Kit** extension (optional, recommended)
- *(optional)* EF Core CLI for manual migrations: `dotnet tool install --global dotnet-ef --version 8.0.11`

## Installation

```bash
# 1. Get the source code and open the project folder
cd Project_MVC

# 2. Restore the NuGet packages
dotnet restore

# 3. Build
dotnet build
```

## Configuration

All settings are in `appsettings.json`.

### Connection string

Replace `YOUR_SERVER_NAME`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=YOUR_SERVER_NAME;Database=FootballBookingDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```

| Your setup | Connection string |
|---|---|
| SQL Server Express (Windows login) | `Server=.\\SQLEXPRESS;Database=FootballBookingDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true` |
| LocalDB | `Server=(localdb)\\MSSQLLocalDB;Database=FootballBookingDb;Trusted_Connection=True;MultipleActiveResultSets=true` |
| Default instance (Windows login) | `Server=localhost;Database=FootballBookingDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true` |
| SQL login / Docker | `Server=localhost,1433;Database=FootballBookingDb;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=true` |

> In JSON, write a backslash twice: `.\\SQLEXPRESS`, `(localdb)\\MSSQLLocalDB`.

### Other settings

```json
"Booking": {
  "PaymentTimeoutMinutes": 15,   // unpaid field / training bookings are cancelled after this
  "MaxDaysAhead": 30,            // how far ahead customers can book
  "CleanupIntervalSeconds": 30   // how often the auto-cancel job runs
},
"SocialLinks": {                 // footer icons: put the club's pages here
  "Facebook": "https://www.facebook.com/",
  "Instagram": "https://www.instagram.com/"
},
"FieldPricing": {                // default price of a NEW field by type (the real price is edited per field)
  "5-a-side": 300, "7-a-side": 500, "11-a-side": 900
},
"DefaultCoachPrice": 150,        // pre-filled when adding a coach
"SeedAdmin": {                   // admin account created on first run (only if no admin exists)
  "Name": "Club Admin", "Email": "admin@7agzk.local", "Phone": "01000000000", "Password": "Admin@12345"
}
```

Change `SeedAdmin:Password` before the first run. To keep it out of the file, use user secrets:

```bash
dotnet user-secrets init
dotnet user-secrets set "SeedAdmin:Password" "Your-Strong-Passw0rd"
```

## Database setup and migrations

**Automatic (default).** On every start the app applies pending EF Core migrations (`Database.MigrateAsync()`),
then `DbSeeder` inserts starting data into empty tables:

- the admin account (from `SeedAdmin`)
- 3 fields: 5-a-side (300 EGP/h), 7-a-side (500), 11-a-side (900)
- 3 coaches with portraits and a price of 150 EGP per session
- hourly slots from 4 PM to 12 AM for the next 7 days on every field
- 3 morning training sessions (10:00–11:30 AM, 12 players) on the next 3 days

**Manual alternatives**

```bash
# with the EF Core CLI
dotnet ef database update

# list the migrations
dotnet ef migrations list
```

Or create an empty database named `FootballBookingDb` and run `Database/CreateDatabase.sql` in SSMS or Azure Data Studio
(the script is idempotent; the starting data is still added when the app starts).

**Start over:** `dotnet ef database drop` (or drop the database in SSMS), then run the app again.

## Running the project

```bash
cd Project_MVC
dotnet run
```

The default launch profile (`http`) listens on **http://localhost:5142**.
Other options:

```bash
dotnet run --launch-profile https        # https://localhost:7297 and http://localhost:5142
dotnet run --urls http://localhost:5200  # if port 5142 is in use
```

In VS Code you can also press **F5** (`.vscode/launch.json` is included).

## Accessing the application

| Page | URL |
|---|---|
| Home | http://localhost:5142/ |
| Field booking (example) | http://localhost:5142/Fields/Book/1 |
| Training Sessions | http://localhost:5142/Training |
| Register / Log in | http://localhost:5142/Account/Register · http://localhost:5142/Account/Login |
| My bookings (customer) | http://localhost:5142/Bookings |
| Admin dashboard | http://localhost:5142/Admin |

### Log in as Admin

| | |
|---|---|
| Email | `admin@7agzk.local` |
| Password | `Admin@12345` (or the value you set in `SeedAdmin:Password` before the first run) |

After login the admin is redirected to `/Admin`. Customers create their own accounts from **Register**.

## API information

7agzk is a server-rendered MVC application: its **53 endpoints** (in 11 controllers) return HTML pages, redirects,
or JSON (`GET /Fields/Slots`). Forms post `application/x-www-form-urlencoded` (or `multipart/form-data` for image uploads),
and every POST needs the anti-forgery token `__RequestVerificationToken`. Full details are in **API_Documentation.pdf**.

| Module | Main routes | Access |
|---|---|---|
| Home | `GET /`, `GET /Home/Error`, `GET /Home/StatusCode/{code}` | Public |
| Account | `GET/POST /Account/Register`, `GET/POST /Account/Login`, `POST /Account/Logout`, `GET /Account/AccessDenied` | Public (Logout: signed in) |
| Fields | `GET /Fields`, `GET /Fields/Book/{id}?date=`, `GET /Fields/Slots?fieldId=&date=` (JSON) | Public |
| Bookings | `GET /Bookings`, `POST /Bookings/Create`, `GET /Bookings/Payment/{id}`, `POST /Bookings/Pay/{id}`, `POST /Bookings/Cancel/{id}` | Customer |
| Training | `GET /Training?coachId=` (public), `POST /Training/Book/{id}`, `GET /Training/Payment/{id}`, `POST /Training/Pay/{id}`, `POST /Training/Cancel/{id}` | Customer |
| Admin | `/Admin`, `/Admin/Fields…`, `/Admin/TimeSlots…`, `/Admin/Bookings…`, `/Admin/Coaches…`, `/Admin/Training…` | Admin |

Example — the only JSON endpoint:

```http
GET /Fields/Slots?fieldId=1&date=2026-12-11
```

```json
[
  { "id": 18, "start": "17:00", "end": "18:00", "label": "5 PM – 6 PM",
    "shortLabel": "5–6", "period": "PM", "state": "available", "price": 300 }
]
```

`state` is one of `available`, `booked`, `unavailable`, `past`, `training`.

## Screenshots

| Home | Field booking |
|---|---|
| ![Home](screenshots/home_hero.jpg) | ![Field booking](screenshots/field_booking.jpg) |

| Payment (PayPal) | My bookings |
|---|---|
| ![Payment](screenshots/payment_field.jpg) | ![My bookings](screenshots/my_bookings.jpg) |

| Training Sessions | Admin dashboard |
|---|---|
| ![Training](screenshots/training_all.jpg) | ![Dashboard](screenshots/admin_dashboard_top.jpg) |

| Admin – bookings | Admin – training session and players |
|---|---|
| ![Admin bookings](screenshots/admin_bookings.jpg) | ![Admin training](screenshots/admin_training_edit.jpg) |

| Mobile – home | Mobile – booking |
|---|---|
| ![Mobile home](screenshots/m_home.jpg) | ![Mobile booking](screenshots/m_booking_top.jpg) |

## Notes and limitations

- **PayPal is simulated.** *Pay with PayPal* marks the booking as Paid and stores a `PP-…` reference; no PayPal API is called
  and no money moves. To take real payments, replace `PayAsync` in `BookingService` / `TrainingService` with the PayPal Orders API.
- **Refunded** is a payment status only; no money is returned automatically.
- A time slot points to at most one booking, so a cancelled field booking no longer shows its date and time ("Hours released").
- Not implemented: email/SMS notifications, password reset, profile editing, report export, Arabic interface.

### Troubleshooting

- *"A network-related or instance-specific error…"* — check the server name and that SQL Server is running.
- *Certificate error* — keep `TrustServerCertificate=True` in the connection string.
- *Old CSS/JS after updating* — hard-refresh the browser (Ctrl+F5).

### Image credits

`wwwroot/images/hero-pitch.jpg` — photo by Izuddin Helmi Adnan on Unsplash, used under the
[Unsplash License](https://unsplash.com/license). Field pictures and coach portraits are original illustrations made for this project.
