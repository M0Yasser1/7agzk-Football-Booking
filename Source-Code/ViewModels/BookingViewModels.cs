using System.ComponentModel.DataAnnotations;

namespace Project_MVC.ViewModels
{
    public class CreateBookingInput
    {
        [Required]
        public int FieldId { get; set; }

        [Required]
        public DateOnly Date { get; set; }

        [Required(ErrorMessage = "Please select at least one available hour.")]
        [MinLength(1, ErrorMessage = "Please select at least one available hour.")]
        public List<int> SlotIds { get; set; } = new();
    }

    public class BookingSummaryViewModel
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public int? FieldId { get; set; }
        public string? FieldName { get; set; }
        public string? FieldType { get; set; }
        public string? FieldImage { get; set; }
        public DateOnly? Date { get; set; }
        public string? TimeLabel { get; set; }
        public int Hours { get; set; }
        public double Total { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? CancelledAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public string? PaymentRef { get; set; }
        public string? PaymentMethod { get; set; }
        public string? PaymentStatus { get; set; }
        public DateTime? PaidAt { get; set; }

        public bool HasSlots => FieldName != null;
    }

    public class PaymentPageViewModel
    {
        public BookingSummaryViewModel Booking { get; set; } = null!;
        public double PricePerHour { get; set; }
    }
}
