namespace EtlService.Domain.Entities;

public class SessionError
{
    public long Id { get; set; }
    public string SessionId { get; set; } = default!;
    public string StoreId { get; set; } = default!;
    public string ErrorType { get; set; } = default!;
    public string? ErrorMessage { get; set; }
    public string SourceEventId { get; set; } = default!;
    public DateTime EventTimestampUtc { get; set; }
    public DateTime BusinessDate { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
