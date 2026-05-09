namespace EtlService.Infrastructure.Repositories;

using EtlService.Application.Interfaces;
using EtlService.Domain.Entities;
using EtlService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public class ProcessingAuditRepository : IProcessingAuditRepository
{
    private readonly EtlDbContext _db;
    public ProcessingAuditRepository(EtlDbContext db) => _db = db;

    public async Task<ProcessingAuditLog> CreateAuditLogAsync(ProcessingAuditLog log, CancellationToken ct = default)
    {
        _db.ProcessingAuditLogs.Add(log);
        await _db.SaveChangesAsync(ct);
        return log;
    }

    public async Task UpdateAuditLogAsync(ProcessingAuditLog log, CancellationToken ct = default)
    {
        _db.ProcessingAuditLogs.Update(log);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<ProcessingAuditLog?> GetLatestByStoreAndDateAsync(string storeId, DateTime businessDate, CancellationToken ct = default)
        => await _db.ProcessingAuditLogs
            .Where(l => l.StoreId == storeId && l.BusinessDate == businessDate.Date)
            .OrderByDescending(l => l.StartedAtUtc)
            .FirstOrDefaultAsync(ct);
}
