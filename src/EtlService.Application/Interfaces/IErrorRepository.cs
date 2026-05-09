namespace EtlService.Application.Interfaces;

using EtlService.Domain.Entities;

public interface IErrorRepository
{
    Task InsertErrorsAsync(IEnumerable<SessionError> errors, CancellationToken cancellationToken = default);
    Task DeleteErrorsByStoreAndDateAsync(string storeId, DateTime businessDate, CancellationToken cancellationToken = default);
}
