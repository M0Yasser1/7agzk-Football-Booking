namespace Project_MVC.Models
{
    public class Field
    {
        public int Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? FieldImage { get; set; }

        // Added: hourly price of this field (EGP), editable by the admin.
        public double Price { get; set; }

        public List<TimeSlot> timeSlots { get; set; } = new();
        public List<TrainingSession> trainingsessions { get; set; } = new();
    }
}
