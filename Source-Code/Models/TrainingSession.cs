using System.ComponentModel.DataAnnotations.Schema;

namespace Project_MVC.Models
{
    public class TrainingSession
    {
        public int Id { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public double price { get; set; }
        public int MaxPlayer { get; set; }

        [ForeignKey(nameof(field))]
        public int FieldId { get; set; }
        public Field field { get; set; } = null!;

        [ForeignKey(nameof(Coach))]
        public int CoachId { get; set; }
        public Coach Coach { get; set; } = null!;

        // Approved change: the foreign key moved to TrainingBooking.TrainingSessionId,
        // so many customers can book the same group session (up to MaxPlayer).
        public List<TrainingBooking> trainingBookings { get; set; } = new();
    }
}
