using System.ComponentModel.DataAnnotations;
using Project_MVC.Models;

namespace Project_MVC.ViewModels
{
    public class FieldFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Field name is required.")]
        [StringLength(100, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Field type is required.")]
        [Display(Name = "Field type")]
        public string Type { get; set; } = FieldTypes.FiveASide;

        [Required(ErrorMessage = "Description is required.")]
        [StringLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public string Status { get; set; } = FieldStatuses.Active;

        [Required(ErrorMessage = "Price is required.")]
        [Range(1, 100000, ErrorMessage = "Price must be between 1 and 100,000 EGP.")]
        [Display(Name = "Price per hour (EGP)")]
        public double? Price { get; set; }

        [Display(Name = "Field image")]
        public IFormFile? Image { get; set; }

        public string? ExistingImage { get; set; }

        [Display(Name = "Remove current image")]
        public bool RemoveImage { get; set; }
    }

    public class AdminFieldRowViewModel
    {
        public Field Field { get; set; } = null!;
        public double PricePerHour { get; set; }
        public int UpcomingAvailableSlots { get; set; }
        public int ActiveBookings { get; set; }
    }

    public class SlotGenerateViewModel
    {
        [Required, Display(Name = "Field")]
        public int FieldId { get; set; }

        [Required, Display(Name = "From date")]
        public DateOnly FromDate { get; set; }

        [Required, Display(Name = "To date")]
        public DateOnly ToDate { get; set; }

        [Range(0, 23, ErrorMessage = "Opening hour must be between 0 and 23.")]
        [Display(Name = "Opening hour")]
        public int FromHour { get; set; } = 16;

        [Range(1, 24, ErrorMessage = "Closing hour must be between 1 and 24 (24 = midnight).")]
        [Display(Name = "Closing hour")]
        public int ToHour { get; set; } = 24;
    }

    public class SlotFormViewModel
    {
        public int Id { get; set; }

        [Required, Display(Name = "Field")]
        public int FieldId { get; set; }

        [Required]
        public DateOnly Date { get; set; }

        [Required, Display(Name = "Start time")]
        public TimeOnly StartTime { get; set; }

        [Required, Display(Name = "End time")]
        public TimeOnly EndTime { get; set; }

        [Required]
        public string Status { get; set; } = SlotStatuses.Available;
    }

    public class AdminSlotRowViewModel
    {
        public TimeSlot Slot { get; set; } = null!;
        public string Label { get; set; } = string.Empty;
        public string? CustomerName { get; set; }
        public string? BookingStatus { get; set; }
        public bool OverlapsTraining { get; set; }
    }

    public class AdminSlotsPageViewModel
    {
        public List<Field> Fields { get; set; } = new();
        public int? FieldId { get; set; }
        public DateOnly Date { get; set; }
        public List<AdminSlotRowViewModel> Slots { get; set; } = new();
        public SlotGenerateViewModel Generate { get; set; } = new();
        public double? PricePerHour { get; set; }
    }

    public class AdminBookingsPageViewModel
    {
        public List<BookingSummaryViewModel> Bookings { get; set; } = new();
        public string? Status { get; set; }
        public DateOnly? Date { get; set; }
        public string? Search { get; set; }
    }

    public class RevenueRow
    {
        public string Label { get; set; } = string.Empty;
        public int Bookings { get; set; }
        public double Revenue { get; set; }
    }

    public class AdminDashboardViewModel
    {
        public int FieldsCount { get; set; }
        public int CustomersCount { get; set; }
        public int TodayBookings { get; set; }
        public int PendingBookings { get; set; }
        public int PaidBookings { get; set; }
        public int CancelledBookings { get; set; }
        public double TotalRevenue { get; set; }
        public double FieldRevenue { get; set; }
        public double TrainingRevenue { get; set; }
        public double MonthRevenue { get; set; }
        public int UpcomingSessions { get; set; }
        public int TrainingPlayers { get; set; }
        public List<RevenueRow> RevenueByField { get; set; } = new();
        public List<RevenueRow> RevenueLast7Days { get; set; } = new();
        public List<BookingSummaryViewModel> RecentBookings { get; set; } = new();
        public List<Field> FieldPrices { get; set; } = new();
        public List<Coach> CoachPrices { get; set; } = new();
    }
}
