namespace EtlService.IntegrationTests;

using EtlService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

public class TestWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithDatabase("etl_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Replace real DbContext with test container
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<EtlDbContext>));
            if (descriptor != null) services.Remove(descriptor);

            services.AddDbContext<EtlDbContext>(options =>
                options.UseNpgsql(_postgres.GetConnectionString()));

            // Replace CosmosDB with emulator (not trying to connect at test time)
            var cosmosDescriptor = services.SingleOrDefault(d => d.ServiceType == typeof(Microsoft.Azure.Cosmos.CosmosClient));
            if (cosmosDescriptor != null) services.Remove(cosmosDescriptor);
            services.AddSingleton<Microsoft.Azure.Cosmos.CosmosClient>(_ =>
                new Microsoft.Azure.Cosmos.CosmosClient(
                    "AccountEndpoint=https://localhost:8081/;AccountKey=C2y6yDjf5/R+ob0N8A7Cgv30VRDJIWEHLM+4QDU5DE2nQ9nDuVTqobD4b8mGGyPMbIZnqyMzsN1lru4yfkZMrg==",
                    new Microsoft.Azure.Cosmos.CosmosClientOptions
                    {
                        HttpClientFactory = () =>
                        {
                            var handler = new HttpClientHandler { ServerCertificateCustomValidationCallback = (_, _, _, _) => true };
                            return new HttpClient(handler);
                        },
                        ConnectionMode = Microsoft.Azure.Cosmos.ConnectionMode.Gateway
                    }));

            // Ensure DB is created
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<EtlDbContext>();
            db.Database.EnsureCreated();
        });
    }
}
