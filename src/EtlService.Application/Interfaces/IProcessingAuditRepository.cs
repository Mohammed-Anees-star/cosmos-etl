namespace EtlService.Application.Interfaces;

using EtlService.Domain.Entities;

public interface IProcessingAuditRepository
{
    Task<ProcessingAuditLog> CreateAuditLogAsync(ProcessingAuditLog log, CancellationToken cancellationToken = default);
    Task UpdateAuditLogAsync(ProcessingAuditLog log, CancellationToken cancellationToken = default);
    Task<ProcessingAuditLog?> GetLatestByStoreAndDateAsync(string storeId, DateTime businessDate, CancellationToken cancellationToken = default);
}
