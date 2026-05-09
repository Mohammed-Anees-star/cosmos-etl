namespace EtlService.Worker;

using EtlService.Application.Interfaces;
using EtlService.Application.Models;
using EtlService.Application.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

public class NightlyProcessingWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<NightlyProcessingWorker> _logger;

    public NightlyProcessingWorker(IServiceScopeFactory scopeFactory, ILogger<NightlyProcessingWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Nightly Processing Worker started");

        while (!stoppingToken.IsCancellationRequested)
        {
            var nextRun = GetNextRunTime();
            var delay = nextRun - DateTime.UtcNow;

            _logger.LogInformation("Next nightly ETL run scheduled at {NextRun:yyyy-MM-dd HH:mm:ss} UTC (in {Delay})", nextRun, delay);

            if (delay > TimeSpan.Zero)
                await Task.Delay(delay, stoppingToken);

            if (!stoppingToken.IsCancellationRequested)
                await RunNightlyProcessingAsync(stoppingToken);
        }
    }

    private async Task RunNightlyProcessingAsync(CancellationToken ct)
    {
        _logger.LogInformation("Starting nightly ETL processing run");
        var businessDate = DateTime.UtcNow.Date.AddDays(-1); // Previous calendar day

        using var scope = _scopeFactory.CreateScope();
        var storeRepo = scope.ServiceProvider.GetRequiredService<IStoreRepository>();
        var etl = scope.ServiceProvider.GetRequiredService<EtlOrchestrationService>();

        var stores = (await storeRepo.GetAllAsync(ct)).Where(s => s.IsActive).ToList();
        _logger.LogInformation("Processing {StoreCount} active stores for {BusinessDate:yyyy-MM-dd}", stores.Count, businessDate);

        foreach (var store in stores)
        {
            try
            {
                await etl.ProcessStoreAsync(new ProcessingRequest
                {
                    StoreId = store.StoreId,
                    BusinessDate = businessDate
                }, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process store {StoreId}", store.StoreId);
            }
        }

        _logger.LogInformation("Nightly ETL processing run completed");
    }

    private DateTime GetNextRunTime()
    {
        var now = DateTime.UtcNow;
        var todayRun = new DateTime(now.Year, now.Month, now.Day, 2, 0, 0, DateTimeKind.Utc); // 02:00 UTC
        return now < todayRun ? todayRun : todayRun.AddDays(1);
    }
}
