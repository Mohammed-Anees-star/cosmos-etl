namespace EtlService.Infrastructure.Repositories;

using EtlService.Application.Interfaces;
using EtlService.Domain.Entities;
using EtlService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public class SessionRepository : ISessionRepository
{
    private readonly EtlDbContext _db;
    public SessionRepository(EtlDbContext db) => _db = db;

    public async Task UpsertSessionsAsync(IEnumerable<CustomerSession> sessions, CancellationToken ct = default)
    {
        foreach (var session in sessions)
        {
            var existing = await _db.Sessions.FindAsync(new object[] { session.SessionId }, ct);
            if (existing != null)
                _db.Entry(existing).CurrentValues.SetValues(session);
            else
                _db.Sessions.Add(session);
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteSessionsByStoreAndDateAsync(string storeId, DateTime businessDate, CancellationToken ct = default)
    {
        var date = businessDate.Date;
        await _db.Sessions
            .Where(s => s.StoreId == storeId && s.BusinessDate == date)
            .ExecuteDeleteAsync(ct);
    }

    public async Task<IEnumerable<CustomerSession>> GetSessionsByStoreAndDateAsync(string storeId, DateTime businessDate, CancellationToken ct = default)
    {
        var date = businessDate.Date;
        return await _db.Sessions
            .Where(s => s.StoreId == storeId && s.BusinessDate == date)
            .ToListAsync(ct);
    }
}
