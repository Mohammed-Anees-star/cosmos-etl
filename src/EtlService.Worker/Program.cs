using EtlService.Application.Services;
using EtlService.Infrastructure.Extensions;
using EtlService.Infrastructure.Persistence;
using EtlService.Worker;
using Microsoft.EntityFrameworkCore;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((ctx, services) =>
    {
        services.AddInfrastructure(ctx.Configuration);
        services.AddScoped<SessionBuilderService>();
        services.AddScoped<ErrorExtractorService>();
        services.AddScoped<MetricsAggregatorService>();
        services.AddScoped<EtlOrchestrationService>();
        services.AddHostedService<NightlyProcessingWorker>();
    })
    .Build();

// Auto-migrate
using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EtlDbContext>();
    await db.Database.MigrateAsync();
}

await host.RunAsync();
