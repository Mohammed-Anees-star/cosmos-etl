namespace EtlService.Infrastructure.Cosmos;

using EtlService.Application.Interfaces;
using EtlService.Application.Models;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using System.Runtime.CompilerServices;

public class CosmosEventReader : ICosmosEventReader
{
    private readonly CosmosClient _cosmosClient;
    private readonly CosmosSettings _settings;
    private readonly ILogger<CosmosEventReader> _logger;

    public CosmosEventReader(CosmosClient cosmosClient, IOptions<CosmosSettings> settings, ILogger<CosmosEventReader> logger)
    {
        _cosmosClient = cosmosClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public async IAsyncEnumerable<CosmosEvent> ReadEventsByStoreAndDateAsync(
        string storeId,
        DateTime businessDate,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var container = _cosmosClient.GetContainer(_settings.DatabaseName, _settings.ContainerName);
        var startDate = businessDate.Date;
        var endDate = startDate.AddDays(1);

        var query = new QueryDefinition(
            "SELECT * FROM c WHERE c.storeId = @storeId AND c.eventTimestampUtc >= @startDate AND c.eventTimestampUtc < @endDate")
            .WithParameter("@storeId", storeId)
            .WithParameter("@startDate", startDate.ToString("o"))
            .WithParameter("@endDate", endDate.ToString("o"));

        var requestOptions = new QueryRequestOptions
        {
            PartitionKey = new PartitionKey(storeId),
            MaxItemCount = _settings.PageSize
        };

        using var iterator = container.GetItemQueryIterator<CosmosEventDocument>(query, requestOptions: requestOptions);

        int totalRead = 0;
        while (iterator.HasMoreResults && !cancellationToken.IsCancellationRequested)
        {
            var response = await iterator.ReadNextAsync(cancellationToken);
            foreach (var doc in response)
            {
                totalRead++;
                yield return MapToEvent(doc);
            }

            _logger.LogDebug("Read batch of {Count} events for store {StoreId} (total: {Total})", response.Count, storeId, totalRead);
        }

        _logger.LogInformation("Finished reading {Total} events for store {StoreId} on {BusinessDate:yyyy-MM-dd}", totalRead, storeId, businessDate);
    }

    private CosmosEvent MapToEvent(CosmosEventDocument doc) => new()
    {
        EventId = doc.EventId,
        StoreId = doc.StoreId,
        UserId = doc.UserId,
        Email = doc.Email,
        DeviceId = doc.DeviceId,
        EventType = doc.EventType,
        EventTimestampUtc = DateTime.Parse(doc.EventTimestampUtc),
        Properties = doc.Properties
    };
}

public class CosmosEventDocument
{
    public string EventId { get; set; } = default!;
    public string StoreId { get; set; } = default!;
    public string? UserId { get; set; }
    public string? Email { get; set; }
    public string? DeviceId { get; set; }
    public string EventType { get; set; } = default!;
    public string EventTimestampUtc { get; set; } = default!;
    public Dictionary<string, object>? Properties { get; set; }
}
