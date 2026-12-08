using Project_MVC.Models;

namespace Project_MVC.ViewModels
{
    public class FieldCardViewModel
    {
        public Field Field { get; set; } = null!;
        public double PricePerHour { get; set; }
    }

    public class CoachCardViewModel
    {
        public Coach Coach { get; set; } = null!;
        public int UpcomingSessions { get; set; }
    }

    public class HomeViewModel
    {
        public List<FieldCardViewModel> Fields { get; set; } = new();
        public List<Coach> Coaches { get; set; } = new();
        /// <summary>Number of upcoming sessions per coach id (shown on the coach cards).</summary>
        public Dictionary<int, int> UpcomingSessionsByCoach { get; set; } = new();
    }

    public class FieldBookingViewModel
    {
        public Field Field { get; set; } = null!;
        public double PricePerHour { get; set; }
        public DateOnly SelectedDate { get; set; }
        public DateOnly MinDate { get; set; }
        public DateOnly MaxDate { get; set; }
        public int PaymentTimeoutMinutes { get; set; }
        public List<SlotViewModel> Slots { get; set; } = new();
    }

    /// <summary>One hourly slot as shown on the booking page (also returned as JSON).</summary>
    public class SlotViewModel
    {
        public int Id { get; set; }
        public string Start { get; set; } = string.Empty;   // "18:00"
        public string End { get; set; } = string.Empty;     // "19:00"
        public string Label { get; set; } = string.Empty;   // "6 PM – 7 PM"
        public string ShortLabel { get; set; } = string.Empty; // "6–7"
        public string Period { get; set; } = string.Empty;  // "PM", or "AM–PM" / "PM–AM" when it crosses noon/midnight
        public string State { get; set; } = string.Empty;   // available | booked | unavailable | past | training
        public double Price { get; set; }
    }
}
