namespace EtlService.Domain.Entities;

public class ProcessingAuditLog
{
    public long Id { get; set; }
    public string StoreId { get; set; } = default!;
    public DateTime BusinessDate { get; set; }
    public string Status { get; set; } = default!;  // Pending, Running, Completed, Failed
    public int EventsRead { get; set; }
    public int SessionsCreated { get; set; }
    public int ErrorsExtracted { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
