namespace EtlService.Application.Models;

public class StoreDto
{
    public string StoreId { get; set; } = default!;
    public string StoreName { get; set; } = default!;
    public string Timezone { get; set; } = "UTC";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime ModifiedAtUtc { get; set; }
}

public class CreateStoreRequest
{
    public string StoreId { get; set; } = default!;
    public string StoreName { get; set; } = default!;
    public string Timezone { get; set; } = "UTC";
}

public class UpdateStoreRequest
{
    public string StoreName { get; set; } = default!;
    public string Timezone { get; set; } = "UTC";
    public bool IsActive { get; set; } = true;
}
