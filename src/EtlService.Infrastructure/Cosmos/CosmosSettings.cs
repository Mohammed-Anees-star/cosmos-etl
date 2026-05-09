namespace EtlService.Infrastructure.Cosmos;

public class CosmosSettings
{
    public const string SectionName = "CosmosDb";
    public string ConnectionString { get; set; } = default!;
    public string DatabaseName { get; set; } = "RetailEvents";
    public string ContainerName { get; set; } = "CustomerEvents";
    public int PageSize { get; set; } = 1000;
}
