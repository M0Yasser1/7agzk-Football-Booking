using Microsoft.Extensions.Options;

namespace Project_MVC.Services
{
    /// <summary>
    /// Background job: every few seconds, cancels Pending field and training bookings that passed
    /// the payment time limit (Booking:PaymentTimeoutMinutes) so their hours / places become available again.
    /// </summary>
    public class PendingBookingCleanupService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<PendingBookingCleanupService> _logger;
        private readonly TimeSpan _interval;

        public PendingBookingCleanupService(IServiceScopeFactory scopeFactory,
            IOptions<BookingOptions> options, ILogger<PendingBookingCleanupService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _interval = TimeSpan.FromSeconds(Math.Max(5, options.Value.CleanupIntervalSeconds));
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            using var timer = new PeriodicTimer(_interval);
            do
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var bookings = scope.ServiceProvider.GetRequiredService<BookingService>();
                    await bookings.ExpirePendingBookingsAsync(stoppingToken);
                    var training = scope.ServiceProvider.GetRequiredService<TrainingService>();
                    await training.ExpirePendingAsync(stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to cancel expired bookings.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
    }
}
