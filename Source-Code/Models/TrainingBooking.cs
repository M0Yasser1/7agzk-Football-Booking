using System.ComponentModel.DataAnnotations.Schema;

namespace Project_MVC.Models
{
    public class TrainingBooking
    {
        public int Id { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? DeleteDate { get; set; }
        public String Status { get; set; } = string.Empty;

        [ForeignKey(nameof(user))]
        public int UserId { get; set; }
        public User user { get; set; } = null!;

        // Approved change: each training booking belongs to one training session.
        [ForeignKey(nameof(trainingSession))]
        public int TrainingSessionId { get; set; }
        public TrainingSession trainingSession { get; set; } = null!;

        public PaymentTraining? paymentTraining { get; set; }
    }
}
