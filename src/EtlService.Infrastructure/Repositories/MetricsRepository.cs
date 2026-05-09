namespace EtlService.Infrastructure.Repositories;

using EtlService.Application.Interfaces;
using EtlService.Domain.Entities;
using EtlService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public class MetricsRepository : IMetricsRepository
{
    private readonly EtlDbContext _db;
    public MetricsRepository(EtlDbContext db) => _db = db;

    public async Task UpsertDailyMetricsAsync(DailyStoreMetrics metrics, CancellationToken ct = default)
    {
        var existing = await _db.DailyStoreMetrics
            .FirstOrDefaultAsync(m => m.StoreId == metrics.StoreId && m.BusinessDate == metrics.BusinessDate, ct);

        if (existing != null)
        {
            _db.Entry(existing).CurrentValues.SetValues(metrics);
            existing.ModifiedAtUtc = DateTime.UtcNow;
        }
        else
        {
            _db.DailyStoreMetrics.Add(metrics);
        }
        await _db.SaveChangesAsync(ct);
    }
}
