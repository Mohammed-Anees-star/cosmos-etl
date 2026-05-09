namespace EtlService.Application.Models;

public class ProcessingRequest
{
    public string StoreId { get; set; } = default!;
    public DateTime BusinessDate { get; set; }
    public bool ForceReprocess { get; set; } = false;
}
