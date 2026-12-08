namespace Project_MVC.ViewModels
{
    /// <summary>Data for the shared PayPal payment panel (field bookings and training bookings).</summary>
    public class PayPalPanelViewModel
    {
        public string Controller { get; set; } = string.Empty;
        public int Id { get; set; }
        public double Amount { get; set; }
        public string CancelConfirm { get; set; } = "Cancel this booking?";
    }
}
