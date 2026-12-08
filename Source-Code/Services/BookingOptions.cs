namespace Project_MVC.Services
{
    /// <summary>Bound from the "Booking" section of appsettings.json.</summary>
    public class BookingOptions
    {
        public int PaymentTimeoutMinutes { get; set; } = 15;
        public int MaxDaysAhead { get; set; } = 30;
        public int CleanupIntervalSeconds { get; set; } = 30;
    }
}
