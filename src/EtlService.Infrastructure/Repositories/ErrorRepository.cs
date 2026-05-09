namespace EtlService.Infrastructure.Repositories;

using EtlService.Application.Interfaces;
using EtlService.Domain.Entities;
using EtlService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public class ErrorRepository : IErrorRepository
{
    private readonly EtlDbContext _db;
    public ErrorRepository(EtlDbContext db) => _db = db;

    public async Task InsertErrorsAsync(IEnumerable<SessionError> errors, CancellationToken ct = default)
    {
        _db.SessionErrors.AddRange(errors);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteErrorsByStoreAndDateAsync(string storeId, DateTime businessDate, CancellationToken ct = default)
    {
        var date = businessDate.Date;
        await _db.SessionErrors
            .Where(e => e.StoreId == storeId && e.BusinessDate == date)
            .ExecuteDeleteAsync(ct);
    }
}
