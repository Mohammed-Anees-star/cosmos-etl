namespace EtlService.Application.Interfaces;

using EtlService.Domain.Entities;

public interface IStoreRepository
{
    Task<IEnumerable<Store>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Store?> GetByIdAsync(string storeId, CancellationToken cancellationToken = default);
    Task<Store> CreateAsync(Store store, CancellationToken cancellationToken = default);
    Task<Store?> UpdateAsync(Store store, CancellationToken cancellationToken = default);
}
