# 7agzk — Football Pitch Booking (ASP.NET Core MVC)

A booking website for one football club. Customers book fields by the hour and book places in group
training sessions; admins manage fields, prices, time slots, coaches, training sessions and bookings,
and see revenue.

| | |
|---|---|
| Framework | ASP.NET Core MVC, **.NET 8 (LTS)** — `RollForward=Major`, so it also runs on .NET 9 / 10 |
| Database | Microsoft SQL Server + Entity Framework Core 8 (code-first migrations) |
| Front end | Razor views, custom CSS (`wwwroot/css`), vanilla JavaScript (`wwwroot/js`) — no Bootstrap, no JS frameworks |
| Auth | Cookie authentication, roles `Admin` / `Customer`, passwords hashed with ASP.NET Core's `PasswordHasher` (PBKDF2) |
| Language | English, left-to-right |

---

## 1. Requirements

- **.NET SDK 8.0 or newer** — check with `dotnet --list-sdks` (download: https://dotnet.microsoft.com/download)
- **SQL Server** — any of: SQL Server Express / Developer, LocalDB (comes with Visual Studio), or SQL Server in Docker
- **VS Code** with the **C# Dev Kit** extension (optional but recommended)
- *(optional)* EF Core CLI, only if you want to run migrations by hand: `dotnet tool install --global dotnet-ef --version 8.0.11`

## 2. Configure the connection string

Open `appsettings.json` and replace `YOUR_SERVER_NAME`:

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

> In JSON, a backslash must be written twice: `.\\SQLEXPRESS`, `(localdb)\\MSSQLLocalDB`.

## 3. Create / upgrade the database

**Nothing to do by hand.** On every start the app applies any pending EF Core migration, then inserts the
starting data into empty tables (see §6).

- **New database:** it is created with all tables.
- **Existing database from the first version:** the `AddFieldAndCoachPrices` migration adds the two new
  `Price` columns, and the app fills them once (fields get their type's default price, coaches get
  `DefaultCoachPrice`). Your bookings and accounts are kept.

Alternatives: `dotnet ef database update`, or run `Database/CreateDatabase.sql` (idempotent) in SSMS /
Azure Data Studio on a database called `FootballBookingDb`.

## 4. Run

```bash
cd Project_MVC
dotnet restore
dotnet run
```

Open **http://localhost:5142**. (In VS Code you can also press **F5**; `.vscode/launch.json` is included.)

## 5. Log in as Admin

| | |
|---|---|
| URL | http://localhost:5142/Account/Login |
| Email | `admin@7agzk.local` |
| Password | `Admin@12345` |

The account is created only once, and only when no admin exists, from the `SeedAdmin` section of
`appsettings.json`. Change `SeedAdmin:Password` **before the first run**. For anything beyond local
testing keep the password out of the file, e.g. `dotnet user-secrets set "SeedAdmin:Password" "Your-Strong-Passw0rd"`.

Customers create their own accounts from **Register**.

## 6. Starting data (inserted only into empty tables)

- The admin account (above)
- 3 fields: 5-a-side (300 EGP/h), 7-a-side (500), 11-a-side (900) with built-in pictures
- 3 coaches with illustrated portraits and a price of 150 EGP per session
- Hourly slots **4 PM – 12 AM for the next 7 days** on every field
- 3 morning group training sessions (10:00–11:30 AM, 12 players) on the next 3 days

Upload real photos from *Admin → Fields / Coaches → Edit*; open more hours from *Admin → Time slots*.

## 7. Settings (`appsettings.json`)

```json
"Booking": {
  "PaymentTimeoutMinutes": 15,   // unpaid field / training bookings are cancelled after this
  "MaxDaysAhead": 30,            // how far ahead customers can book
  "CleanupIntervalSeconds": 30   // how often the auto-cancel job runs
},
"SocialLinks": {                 // footer icons — put your club's pages here
  "Facebook": "https://www.facebook.com/",
  "Instagram": "https://www.instagram.com/"
},
"FieldPricing": {                // DEFAULT price per type, only used to pre-fill a NEW field's price
  "5-a-side": 300, "7-a-side": 500, "11-a-side": 900
},
"DefaultCoachPrice": 150         // pre-filled when adding a coach
```

The real prices live in the database and are edited by the admin (see §8).

## 8. Features

**Home page** (one page, as in the sketch)
- Hero with a floodlit pitch photo; **Book a Field** and **Training Sessions** scroll to their sections
- Navigation **Home / Fields / Training / How To Book** scrolls within the home page (no page change); from
  other pages the links open the home page at that section. The active link follows the scroll.
- Fields with hourly price and **Book**
- One **Coach / Training** section that works like Fields: each coach card (photo, description, upcoming
  sessions, price) has **Book Training Session**, which opens the Training Sessions page for that coach
- How To Book steps; footer with **Facebook** and **Instagram** links (open in a new tab)

**Customer**
- Register / log in / log out
- Field booking page: date → hourly slot cards → tap **any available hours** (gaps allowed, no limit) → total.
  The booking shows its hours as ranges, e.g. "4 PM – 6 PM, 8 PM – 9 PM".
- **Training Sessions page** (`/Training`, or `/Training?coachId=2` for one coach): upcoming sessions with
  date, time, field, price and places left; filter by coach; **Book a place**
- Payment page with **PayPal** as the only method → booking becomes **Paid** with a `PP-…` reference
- Training: book one place in a session (until it is full), pay with PayPal, cancel while unpaid
- **My bookings**: field bookings and training bookings with status and payment reference
- Unpaid bookings (field or training) are cancelled automatically after 15 minutes

**Admin** (`/Admin`)
- Dashboard: total revenue (fields + training), this month, last 7 days, by field and by coach, booking
  counts, all current field and coach prices (click a price to edit it)
- **Fields**: add / edit / delete, type, status, image, **price per hour**. A new price shows on the website
  immediately and applies to all free hours; hours already booked keep the price the customer booked at.
- **Time slots**: generate hourly slots for a date range, add / edit / delete single slots
- **Bookings**: filter, mark paid (cash at club), cancel (paid → payment *Refunded*)
- **Coaches**: add / edit / delete, photo upload, **price per player per session**. A new price also applies
  to that coach's sessions that haven't started; places already paid keep their amount.
- **Training sessions**: create / edit / delete (coach, field, date, start, duration, max players), see the
  players of a session, mark a place paid or cancel it. The price of a session is its coach's price.

**Rules enforced on the server**
- No double booking, including simultaneous requests (conditional `UPDATE … WHERE BookingId IS NULL` in a transaction)
- Hours in one booking: same field and date, available, in the future, within the booking window (gaps allowed)
- Training capacity: a row lock on the session makes "count places + insert" atomic, so a session can
  never go over `MaxPlayer`, even when many customers book at the same moment; one place per customer
- Training vs field bookings never overlap (both directions); a coach can't be in two sessions at once;
  two sessions can't share a field at the same time; free hours under a session are closed to customers
- Max players can't be set below the places already booked; sessions with players and coaches with
  sessions can't be deleted
- Anti-forgery tokens on every form, role-based authorization, server-side validation on every input

### About the PayPal payment

The PayPal option is **simulated**: clicking *Pay with PayPal* marks the booking as Paid and stores a
`PP-…` reference, but no PayPal account is contacted and no money moves. To take real payments you need
a PayPal business account and its REST API credentials, then replace `PayAsync` in `BookingService` /
`TrainingService` with the PayPal Orders API (create order → customer approves → capture).

## 9. Database mapping

Your original models are kept with their table/column names. Schema changes, all approved:

| Change | Why |
|---|---|
| `User.PasswordHash` added | secure login without ASP.NET Identity tables |
| `TimeSlot.BookingId` → nullable | a free slot has no booking yet |
| FK moved: `TrainingSession.trainingBookingId` removed, `TrainingBooking.TrainingSessionId` added | many customers can book the same group session (up to `MaxPlayer`) |
| **`Field.Price`** added (migration `AddFieldAndCoachPrices`) | the admin edits each field's hourly price |
| **`Coach.Price`** added (same migration) | the admin edits each coach's price; it is copied to the coach's upcoming `TrainingSession.price` |

No new tables. Extra indexes: unique `Users.Email`, unique `(FieldId, Date, StartTime)` on `TimeSlots`,
unique `TransactionRef` on both payment tables.

Status values: Booking / TrainingBooking `Pending / Paid / Cancelled` · TimeSlot `Available / Reserved / Booked / Unavailable`
· Payment / PaymentTraining `Paid / Refunded` · Field `Active / Maintenance` · Role `Admin / Customer`.

**Known limitation (caused by the schema):** a slot points to at most one booking, so when a field booking
is cancelled its slots are released and the cancelled booking no longer shows its date/time ("Hours released").

## 10. Project structure

```
Project_MVC/
├── Controllers/   Home, Fields, Bookings, Training (Training Sessions page), Account,
│                  AdminDashboard, AdminFields, AdminTimeSlots, AdminBookings, AdminCoaches, AdminTraining
├── Models/        User, Field, TimeSlot, Booking, Payment, Coach, TrainingSession, TrainingBooking, PaymentTraining, AppConstants
├── ViewModels/    page & form models
├── Services/      BookingService, TrainingService, TimeSlotService, FieldPricingService, ImageStorageService,
│                  PendingBookingCleanupService, options classes
├── Data/          AppDbContext, DbSeeder, Migrations/
├── Database/      CreateDatabase.sql
├── Views/         Razor views (public layout + admin layout)
├── wwwroot/css    site.css, admin.css
├── wwwroot/js     site.js, booking.js, admin.js
├── wwwroot/images hero-pitch.jpg, fields/, coaches/ (uploads go to images/uploads/)
├── Program.cs
└── appsettings.json
```

## 11. Image credits

- `wwwroot/images/hero-pitch.jpg` — photo by Izuddin Helmi Adnan on Unsplash, free to use under the
  [Unsplash License](https://unsplash.com/license) (rotated and cropped).
- Field pictures and coach portraits are original illustrations made for this project.

## 12. Troubleshooting

- **"A network-related or instance-specific error…"** — wrong server name or SQL Server isn't running.
  Try `Server=.\\SQLEXPRESS` or `Server=(localdb)\\MSSQLLocalDB`.
- **Certificate error** — keep `TrustServerCertificate=True` in the connection string.
- **Port 5142 in use** — `dotnet run --urls http://localhost:5200`.
- **Old CSS/JS after updating** — hard-refresh the browser (Ctrl+F5).
- **Start over with a clean database** — `dotnet ef database drop` (or drop it in SSMS), then `dotnet run`.
