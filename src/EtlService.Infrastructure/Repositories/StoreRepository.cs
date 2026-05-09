namespace EtlService.Infrastructure.Repositories;

using EtlService.Application.Interfaces;
using EtlService.Domain.Entities;
using EtlService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

public class StoreRepository : IStoreRepository
{
    private readonly EtlDbContext _db;
    public StoreRepository(EtlDbContext db) => _db = db;

    public async Task<IEnumerable<Store>> GetAllAsync(CancellationToken ct = default)
        => await _db.Stores.OrderBy(s => s.StoreId).ToListAsync(ct);

    public async Task<Store?> GetByIdAsync(string storeId, CancellationToken ct = default)
        => await _db.Stores.FindAsync(new object[] { storeId }, ct);

    public async Task<Store> CreateAsync(Store store, CancellationToken ct = default)
    {
        store.CreatedAtUtc = DateTime.UtcNow;
        store.ModifiedAtUtc = DateTime.UtcNow;
        _db.Stores.Add(store);
        await _db.SaveChangesAsync(ct);
        return store;
    }

    public async Task<Store?> UpdateAsync(Store store, CancellationToken ct = default)
    {
        var existing = await _db.Stores.FindAsync(new object[] { store.StoreId }, ct);
        if (existing == null) return null;
        existing.StoreName = store.StoreName;
        existing.Timezone = store.Timezone;
        existing.IsActive = store.IsActive;
        existing.ModifiedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return existing;
    }
}
