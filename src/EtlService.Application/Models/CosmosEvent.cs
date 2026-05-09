namespace EtlService.Application.Models;

public class CosmosEvent
{
    public string EventId { get; set; } = default!;
    public string StoreId { get; set; } = default!;
    public string? UserId { get; set; }
    public string? Email { get; set; }
    public string? DeviceId { get; set; }
    public string EventType { get; set; } = default!;
    public DateTime EventTimestampUtc { get; set; }
    public Dictionary<string, object>? Properties { get; set; }
}
