namespace Project_MVC.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateOnly CreatedAt { get; set; }

        // Approved change: secure password hash (cookie authentication, no Identity tables).
        public string PasswordHash { get; set; } = string.Empty;

        public List<Booking> bookings { get; set; } = new();
        public List<TrainingBooking> trainingbookings { get; set; } = new();
    }
}
