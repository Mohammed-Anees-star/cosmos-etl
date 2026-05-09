namespace EtlService.Domain.Entities;

public class CustomerSession
{
    public string SessionId { get; set; } = default!;
    public string StoreId { get; set; } = default!;
    public string? UserId { get; set; }
    public string? Email { get; set; }
    public DateTime SessionStartUtc { get; set; }
    public DateTime SessionEndUtc { get; set; }
    public int DurationSeconds { get; set; }
    public int TotalEvents { get; set; }
    public int DeviceCount { get; set; }
    public bool HasCheckout { get; set; }
    public bool HasPurchase { get; set; }
    public bool HasError { get; set; }
    public DateTime BusinessDate { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
