namespace EtlService.Application.Services;

using EtlService.Domain.Entities;
using Microsoft.Extensions.Logging;

public class MetricsAggregatorService
{
    private readonly ILogger<MetricsAggregatorService> _logger;

    public MetricsAggregatorService(ILogger<MetricsAggregatorService> logger)
    {
        _logger = logger;
    }

    public DailyStoreMetrics Aggregate(
        string storeId,
        DateTime businessDate,
        IReadOnlyList<CustomerSession> sessions)
    {
        var now = DateTime.UtcNow;

        if (!sessions.Any())
        {
            return new DailyStoreMetrics
            {
                StoreId = storeId,
                BusinessDate = businessDate,
                CreatedAtUtc = now,
                ModifiedAtUtc = now
            };
        }

        var totalSessions = sessions.Count;
        var uniqueUsers = sessions.Select(s => s.UserId ?? s.Email).Where(u => u != null).Distinct().Count();
        var avgDuration = sessions.Average(s => (double)s.DurationSeconds);
        var totalCheckouts = sessions.Count(s => s.HasCheckout);
        var totalPurchases = sessions.Count(s => s.HasPurchase);
        var totalErrors = sessions.Count(s => s.HasError);

        return new DailyStoreMetrics
        {
            StoreId = storeId,
            BusinessDate = businessDate,
            TotalSessions = totalSessions,
            UniqueSessions = totalSessions,
            UniqueUsers = uniqueUsers,
            AverageSessionDurationSeconds = Math.Round(avgDuration, 2),
            TotalCheckouts = totalCheckouts,
            TotalPurchases = totalPurchases,
            TotalErrors = totalErrors,
            ConversionRate = totalSessions > 0 ? Math.Round((double)totalPurchases / totalSessions * 100, 2) : 0,
            ErrorRate = totalSessions > 0 ? Math.Round((double)totalErrors / totalSessions * 100, 2) : 0,
            CreatedAtUtc = now,
            ModifiedAtUtc = now
        };
    }
}
