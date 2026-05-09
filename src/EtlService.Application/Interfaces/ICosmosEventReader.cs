namespace EtlService.Application.Interfaces;

using EtlService.Application.Models;

public interface ICosmosEventReader
{
    IAsyncEnumerable<CosmosEvent> ReadEventsByStoreAndDateAsync(
        string storeId,
        DateTime businessDate,
        CancellationToken cancellationToken = default);
}
