using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SeatBooking.Application.Bookings;

namespace SeatBooking.Infrastructure.BackgroundJobs;

// Puts seats back on sale when a 10 minute hold runs out without payment
public class HoldCleanupService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<HoldCleanupService> _logger;

    public HoldCleanupService(IServiceScopeFactory scopeFactory, ILogger<HoldCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var bookings = scope.ServiceProvider.GetRequiredService<IBookingService>();

                var released = await bookings.ReleaseExpiredHoldsAsync(stoppingToken);
                if (released > 0)
                    _logger.LogInformation("Released {Count} expired seat holds", released);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Hold cleanup failed");
            }
        }
    }
}
