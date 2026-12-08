using System.ComponentModel.DataAnnotations;
using Project_MVC.Models;

namespace Project_MVC.ViewModels
{
    /// <summary>One upcoming group session as shown on the home page.</summary>
    public class TrainingSessionCardViewModel
    {
        public int Id { get; set; }
        public int CoachId { get; set; }
        public string CoachName { get; set; } = string.Empty;
        public string? CoachImage { get; set; }
        public string FieldName { get; set; } = string.Empty;
        public string FieldType { get; set; } = string.Empty;
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public double Price { get; set; }
        public int MaxPlayer { get; set; }
        public int Booked { get; set; }
        public int? UserBookingId { get; set; }
        public string? UserBookingStatus { get; set; }

        public int SpotsLeft => Math.Max(0, MaxPlayer - Booked);
        public bool IsFull => SpotsLeft == 0;
        public int DurationMinutes => (int)(End - Start).TotalMinutes;
    }

    public class TrainingBookingSummaryViewModel
    {
        public int Id { get; set; }
        public int SessionId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string CoachName { get; set; } = string.Empty;
        public string? CoachImage { get; set; }
        public string FieldName { get; set; } = string.Empty;
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public double Amount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string? PaymentRef { get; set; }
        public string? PaymentMethod { get; set; }
        public string? PaymentStatus { get; set; }
    }

    /// <summary>The dedicated Training Sessions page (/Training).</summary>
    public class TrainingSessionsPageViewModel
    {
        public List<Coach> Coaches { get; set; } = new();
        public Coach? SelectedCoach { get; set; }
        public List<TrainingSessionCardViewModel> Sessions { get; set; } = new();
        public Dictionary<int, int> UpcomingSessionsByCoach { get; set; } = new();
    }

    public class TrainingPaymentPageViewModel
    {
        public TrainingBookingSummaryViewModel Booking { get; set; } = null!;
    }

    public class MyBookingsViewModel
    {
        public List<BookingSummaryViewModel> FieldBookings { get; set; } = new();
        public List<TrainingBookingSummaryViewModel> TrainingBookings { get; set; } = new();
    }

    // ------------------------------------------------------------------ admin

    public class CoachFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(100, MinimumLength = 3)]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
        [StringLength(150)]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(@"^\+?[0-9]{8,15}$", ErrorMessage = "Please enter a valid phone number (8–15 digits).")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Experience / description is required.")]
        [StringLength(1000)]
        [Display(Name = "Experience / description")]
        public string Experience { get; set; } = string.Empty;

        [Required(ErrorMessage = "Price is required.")]
        [Range(1, 100000, ErrorMessage = "Price must be between 1 and 100,000 EGP.")]
        [Display(Name = "Price per player per session (EGP)")]
        public double? Price { get; set; }

        [Display(Name = "Coach photo")]
        public IFormFile? Image { get; set; }

        public string? ExistingImage { get; set; }

        [Display(Name = "Remove current photo")]
        public bool RemoveImage { get; set; }
    }

    public class AdminCoachRowViewModel
    {
        public Coach Coach { get; set; } = null!;
        public int UpcomingSessions { get; set; }
        public int TotalSessions { get; set; }
    }

    public class TrainingSessionFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please choose a coach.")]
        [Display(Name = "Coach")]
        public int? CoachId { get; set; }

        [Required(ErrorMessage = "Please choose a field.")]
        [Display(Name = "Field")]
        public int? FieldId { get; set; }

        [Required(ErrorMessage = "Date is required.")]
        public DateOnly? Date { get; set; }

        [Required(ErrorMessage = "Start time is required.")]
        [Display(Name = "Start time")]
        public TimeOnly? StartTime { get; set; }

        [Range(30, 300, ErrorMessage = "Duration must be between 30 and 300 minutes.")]
        [Display(Name = "Duration (minutes)")]
        public int DurationMinutes { get; set; } = 90;

        [Range(1, 100, ErrorMessage = "Maximum players must be between 1 and 100.")]
        [Display(Name = "Maximum players")]
        public int MaxPlayer { get; set; } = 12;
    }

    public class AdminTrainingRowViewModel
    {
        public TrainingSession Session { get; set; } = null!;
        public int Booked { get; set; }
        public int Paid { get; set; }
    }

    public class AdminTrainingPageViewModel
    {
        public string Show { get; set; } = "upcoming";
        public List<AdminTrainingRowViewModel> Sessions { get; set; } = new();
    }

    public class AdminTrainingFormPageViewModel
    {
        public TrainingSessionFormViewModel Form { get; set; } = new();
        public List<Coach> Coaches { get; set; } = new();
        public List<Field> Fields { get; set; } = new();
        public List<TrainingBookingSummaryViewModel> Participants { get; set; } = new();
        public double? Price { get; set; }
    }
}
