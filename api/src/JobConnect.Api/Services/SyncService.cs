using Microsoft.Extensions.Hosting;

namespace JobConnect.Api.Services;

public class SyncService : BackgroundService
{
    private readonly SyncCoordinator _coordinator;
    private readonly ILogger<SyncService> _logger;
    private readonly TimeSpan _interval;

    public SyncService(SyncCoordinator coordinator, IConfiguration configuration, ILogger<SyncService> logger)
    {
        _coordinator = coordinator;
        _logger = logger;
        _interval = ParseInterval(configuration);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Sync service started with interval {Interval}", _interval);
        // Initial delay to allow services to boot
        await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            await _coordinator.RunSyncAsync(stoppingToken);

            try
            {
                await Task.Delay(_interval, stoppingToken);
            }
            catch (TaskCanceledException)
            {
                // ignore cancellation
            }
        }
    }

    private static TimeSpan ParseInterval(IConfiguration configuration)
    {
        if (int.TryParse(configuration["SYNC_SECONDS"], out var seconds) && seconds > 0)
        {
            return TimeSpan.FromSeconds(seconds);
        }

        var cron = configuration["SYNC_CRON"];
        if (!string.IsNullOrWhiteSpace(cron) && cron.StartsWith("*/", StringComparison.Ordinal))
        {
            var parts = cron.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 0 && int.TryParse(parts[0].TrimStart('*', '/'), out var minutes) && minutes > 0)
            {
                return TimeSpan.FromMinutes(minutes);
            }
        }

        return TimeSpan.FromMinutes(30);
    }
}
