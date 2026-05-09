namespace EtlService.Domain.Entities;

public class Store
{
    public string StoreId { get; set; } = default!;
    public string StoreName { get; set; } = default!;
    public string Timezone { get; set; } = "UTC";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ModifiedAtUtc { get; set; }
}
