namespace EtlService.Application.Interfaces;

using EtlService.Domain.Entities;

public interface IMetricsRepository
{
    Task UpsertDailyMetricsAsync(DailyStoreMetrics metrics, CancellationToken cancellationToken = default);
}
