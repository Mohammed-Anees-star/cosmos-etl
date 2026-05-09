namespace EtlService.Application.Interfaces;

using EtlService.Domain.Entities;

public interface ISessionRepository
{
    Task UpsertSessionsAsync(IEnumerable<CustomerSession> sessions, CancellationToken cancellationToken = default);
    Task DeleteSessionsByStoreAndDateAsync(string storeId, DateTime businessDate, CancellationToken cancellationToken = default);
    Task<IEnumerable<CustomerSession>> GetSessionsByStoreAndDateAsync(string storeId, DateTime businessDate, CancellationToken cancellationToken = default);
}
