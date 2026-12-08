namespace Project_MVC.Models
{
    /// <summary>Allowed string values for the Role / Type / Status columns.</summary>
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Customer = "Customer";
    }

    public static class FieldTypes
    {
        public const string FiveASide = "5-a-side";
        public const string SevenASide = "7-a-side";
        public const string ElevenASide = "11-a-side";

        public static readonly string[] All = { FiveASide, SevenASide, ElevenASide };
    }

    public static class FieldStatuses
    {
        public const string Active = "Active";
        public const string Maintenance = "Maintenance";

        public static readonly string[] All = { Active, Maintenance };
    }

    public static class SlotStatuses
    {
        public const string Available = "Available";
        public const string Reserved = "Reserved";      // held by a Pending booking
        public const string Booked = "Booked";          // booking is Paid
        public const string Unavailable = "Unavailable"; // closed by the admin
    }

    public static class BookingStatuses
    {
        public const string Pending = "Pending";
        public const string Paid = "Paid";
        public const string Cancelled = "Cancelled";
    }

    public static class PaymentMethods
    {
        public const string PayPal = "PayPal";
        public const string CashAtClub = "Cash at club";
    }

    public static class PaymentStatuses
    {
        public const string Paid = "Paid";
        public const string Refunded = "Refunded";
    }
}
