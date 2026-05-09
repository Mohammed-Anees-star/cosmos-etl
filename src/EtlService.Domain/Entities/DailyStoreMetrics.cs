namespace EtlService.Domain.Entities;

public class DailyStoreMetrics
{
    public long Id { get; set; }
    public string StoreId { get; set; } = default!;
    public DateTime BusinessDate { get; set; }
    public int TotalSessions { get; set; }
    public int UniqueSessions { get; set; }
    public int UniqueUsers { get; set; }
    public double AverageSessionDurationSeconds { get; set; }
    public int TotalCheckouts { get; set; }
    public int TotalPurchases { get; set; }
    public int TotalErrors { get; set; }
    public double ConversionRate { get; set; }
    public double ErrorRate { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ModifiedAtUtc { get; set; }
}
