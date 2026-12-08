using System.ComponentModel.DataAnnotations.Schema;

namespace Project_MVC.Models
{
    public class Payment
    {
        public int Id { get; set; }
        public DateTime PaiedAt { get; set; }
        public String Status { get; set; } = string.Empty;
        public double Amount { get; set; }
        public string Method { get; set; } = string.Empty;
        public string TransactionRef { get; set; } = string.Empty;

        [ForeignKey(nameof(booking))]
        public int BookingId { get; set; }
        public Booking booking { get; set; } = null!;
    }
}
