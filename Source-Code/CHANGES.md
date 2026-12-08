# Changes in version 3

## 1. Book hours with gaps
- `Services/BookingService.cs` — the "consecutive hours only" rule is removed; every selected hour is still checked (available, not started, no training session on it)
- `Services/SlotTime.cs` — new `RangesLabel`: a booking's time is shown as ranges, e.g. "4 PM – 6 PM, 8 PM – 9 PM" (My bookings, payment page, admin)
- `wwwroot/js/booking.js` — tap any available hour to add it, tap again to remove it; the summary lists the ranges
- `Views/Fields/Book.cshtml`, `Views/Home/Index.cshtml`, `Views/Account/_AuthSide.cshtml` — texts no longer say "consecutive"

## 2. One Coach / Training section + Training Sessions page
- `Views/Home/Index.cshtml` — the two coach blocks (coach cards + session list) are now one section of coach cards, like Fields
- `Views/Shared/_CoachCard.cshtml` — **new**: coach card with **Book Training Session** → `/Training?coachId=…`
- `Controllers/TrainingController.cs` — `Index` is now the dedicated **Training Sessions page** (all sessions, or one coach's); booking errors return there
- `Views/Training/Index.cshtml` — **new**: coach filter, coach banner, sessions with **Book a place**
- `Services/TrainingService.cs` — `GetUpcomingCountsByCoachAsync` (session counts on the coach cards)
- `Controllers/HomeController.cs`, `ViewModels/HomeViewModels.cs`, `ViewModels/TrainingViewModels.cs` — matching view-model changes
- `Views/Bookings/Index.cshtml` — "Book a session" goes to the Training Sessions page
- `wwwroot/js/home.js` — **deleted** (the session filter moved to the Training page as plain links)

## 3. Profile menu
- `Views/Shared/_Layout.cshtml` — "Book a field" removed from the customer's profile menu (only *My bookings* and *Log out* remain)

## 4. Admin dashboard
- `Views/AdminDashboard/Index.cshtml` — "Manage sessions" and "Manage fields" links removed

## Small fixes
- `wwwroot/css/site.css` — styles for the Training page; page titles no longer touch the screen edge on phones

# Changes in version 2

## 1. Hero image
- `wwwroot/images/hero-pitch.jpg` — **new**: aerial photo of a floodlit pitch (Unsplash License) replaces `hero.svg` (**deleted**)
- `Views/Home/Index.cshtml`, `wwwroot/css/site.css` — hero uses the photo, with a fixed aspect ratio and a rounded frame

## 2 & 7. In-page navigation (nav Fields / Training / How To Book, hero Book a Field / Training Sessions)
- `Views/Shared/_Layout.cshtml` — on the home page the nav links are `#fields`, `#training`, `#how-to-book` (scroll only); on other pages they go to `/#section`
- `Views/Home/Index.cshtml` — hero buttons → `#fields` and `#training`; How-to-book strip buttons → sections
- `wwwroot/js/site.js` — the active nav link follows the scroll position; the mobile menu closes after choosing a link
- `Controllers/HomeController.cs` — the home page shows all active fields (not only 3)

## 3. Coach training (admin + customers)
- `Services/TrainingService.cs` — **new**: session rules (field/coach/booking conflicts), booking with row lock up to `MaxPlayer`, PayPal payment, cancel, auto-expiry
- `Controllers/AdminTrainingController.cs` + `Views/AdminTraining/*` — **new**: list / create / edit / delete sessions, players list, mark paid, cancel
- `Controllers/AdminCoachesController.cs` + `Views/AdminCoaches/*` — **new**: add / edit / delete coaches, photo upload
- `Controllers/TrainingController.cs` + `Views/Training/Payment.cshtml` — **new**: customers book a place, pay, cancel
- `Views/Home/Index.cshtml`, `wwwroot/js/home.js` (**new**) — Training section with upcoming sessions, places left, filter by coach
- `Controllers/BookingsController.cs`, `Views/Bookings/Index.cshtml` — My bookings also lists training bookings
- `Services/PendingBookingCleanupService.cs` — also cancels unpaid training bookings
- `Views/Shared/_AdminLayout.cshtml` — Coaches and Training sessions menu items enabled
- `ViewModels/TrainingViewModels.cs` — **new** view models

## 4. No booking-hours limit
- `Services/BookingService.cs`, `Services/BookingOptions.cs`, `appsettings.json`, `Controllers/FieldsController.cs`,
  `ViewModels/HomeViewModels.cs`, `Views/Fields/Book.cshtml`, `wwwroot/js/booking.js` — `MaxHoursPerBooking` removed (consecutive-hours rule kept)

## 5. Payment: PayPal only, no timer, no warning
- `Views/Shared/_PayPalPanel.cshtml` + `ViewModels/PayPalPanelViewModel.cs` — **new** shared PayPal panel
- `Views/Bookings/Payment.cshtml` — uses it; countdown, card/wallet options and demo warning removed
- `Controllers/BookingsController.cs`, `Services/BookingService.cs`, `Models/AppConstants.cs` — method `PayPal`, references `PP-…`
- `wwwroot/css/site.css` — PayPal styles; unused warning/countdown styles removed

## 6. Footer social links
- `_Layout.cshtml` — Facebook and Instagram icons + links (new tab); `Services/SocialLinksOptions.cs` (**new**), `appsettings.json` → `SocialLinks`

## 8. Coach images
- `wwwroot/images/coaches/coach-1.svg`, `coach-2.svg`, `coach-3.svg` — **new** illustrated portraits
- `Views/Shared/_CoachPhoto.cshtml` — **new** partial (photo, or initials when none)
- `Data/DbSeeder.cs` — gives the starter coaches their portraits (also on an existing database)

## 9 & 10. Editable field and coach prices
- `Models/Field.cs`, `Models/Coach.cs` — new `Price` column each
- `Data/Migrations/*_AddFieldAndCoachPrices.cs` (**new**), `AppDbContextModelSnapshot.cs`, `Database/CreateDatabase.sql`
- `Data/DbSeeder.cs` — fills the new columns once on an existing database
- `Services/FieldPricingService.cs` — now only default prices for new fields
- `Controllers/AdminFieldsController.cs`, `Views/AdminFields/*`, `ViewModels/AdminViewModels.cs`, `wwwroot/js/admin.js` — price field; free slots repriced on change
- `Services/TimeSlotService.cs`, `Controllers/AdminTimeSlotsController.cs`, `Views/AdminTimeSlots/*`, `HomeController`, `FieldsController` — use `Field.Price`
- `AdminCoachesController` — coach price; applies to that coach's upcoming sessions
- `Controllers/AdminDashboardController.cs`, `Views/AdminDashboard/Index.cshtml` — training revenue, live field and coach prices

## Other
- `Program.cs` — registers `TrainingService` and `SocialLinks`
- `Controllers/AdminBookingsController.cs` — uses the `PaymentMethods` constant
- `wwwroot/css/admin.css` — coach avatars, tabs, small layout fixes
- `README.md` — updated
