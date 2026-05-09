namespace EtlService.Infrastructure.Extensions;

using EtlService.Application.Interfaces;
using EtlService.Infrastructure.Cosmos;
using EtlService.Infrastructure.Persistence;
using EtlService.Infrastructure.Repositories;
using Microsoft.Azure.Cosmos;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

public static class InfrastructureServiceExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // PostgreSQL
        services.AddDbContext<EtlDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("PostgreSql")));

        // CosmosDB
        var cosmosSection = configuration.GetSection(CosmosSettings.SectionName);
        var cosmosSettings = cosmosSection.Get<CosmosSettings>()!;
        services.Configure<CosmosSettings>(opts => cosmosSection.Bind(opts));
        services.AddSingleton(_ => new CosmosClient(cosmosSettings.ConnectionString, new CosmosClientOptions
        {
            SerializerOptions = new CosmosSerializationOptions { PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase }
        }));

        // Repositories
        services.AddScoped<ICosmosEventReader, CosmosEventReader>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<IErrorRepository, ErrorRepository>();
        services.AddScoped<IMetricsRepository, MetricsRepository>();
        services.AddScoped<IStoreRepository, StoreRepository>();
        services.AddScoped<IProcessingAuditRepository, ProcessingAuditRepository>();

        return services;
    }
}
