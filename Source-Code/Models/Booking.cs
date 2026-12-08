using System.ComponentModel.DataAnnotations.Schema;

namespace Project_MVC.Models
{
    public class Booking
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? DeleteDate { get; set; }
        public String Status { get; set; } = string.Empty;

        [ForeignKey(nameof(user))]
        public int UserId { get; set; }
        public User user { get; set; } = null!;

        public Payment? payment { get; set; }
        public List<TimeSlot> timeslots { get; set; } = new();
    }
}
