namespace Project_MVC.Models
{
    public class Coach
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Experience { get; set; } = string.Empty;
        public string? CoachImage { get; set; }

        // Added: price per player for one training session with this coach (EGP), editable by the admin.
        public double Price { get; set; }

        public List<TrainingSession> trainingsessions { get; set; } = new();
    }
}
