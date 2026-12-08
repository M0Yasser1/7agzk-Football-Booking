using System.ComponentModel.DataAnnotations.Schema;

namespace Project_MVC.Models
{
    public class TimeSlot
    {
        public int Id { get; set; }
        public TimeOnly StartTime { get; set; }
        public TimeOnly EndTime { get; set; }
        public DateOnly Date { get; set; }
        public double price { get; set; }
        public String Status { get; set; } = string.Empty;

        // Approved change: nullable, because an available slot has no booking yet.
        [ForeignKey(nameof(booking))]
        public int? BookingId { get; set; }
        public Booking? booking { get; set; }

        [ForeignKey(nameof(field))]
        public int FieldId { get; set; }
        public Field field { get; set; } = null!;
    }
}
