using EtlService.Application.Models;
using EtlService.Application.Interfaces;
using EtlService.Application.Services;
using EtlService.Domain.Entities;
using EtlService.Infrastructure.Extensions;
using EtlService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Cosmos ETL API", Version = "v1", Description = "Enterprise ETL Processing System - Stores Management & Processing API" });
});

builder.Services.AddInfrastructure(builder.Configuration);

// Application services
builder.Services.AddScoped<SessionBuilderService>();
builder.Services.AddScoped<ErrorExtractorService>();
builder.Services.AddScoped<MetricsAggregatorService>();
builder.Services.AddScoped<EtlOrchestrationService>();

builder.Services.AddHealthChecks()
    .AddDbContextCheck<EtlDbContext>("postgresql");

var app = builder.Build();

// Auto-migrate on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EtlDbContext>();
    await db.Database.MigrateAsync();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapHealthChecks("/health");

// Stores API
var stores = app.MapGroup("/api/stores").WithTags("Stores");

stores.MapGet("/", async (IStoreRepository repo, CancellationToken ct) =>
{
    var result = await repo.GetAllAsync(ct);
    return Results.Ok(result);
})
.WithSummary("Get all stores");

stores.MapGet("/{id}", async (string id, IStoreRepository repo, CancellationToken ct) =>
{
    var store = await repo.GetByIdAsync(id, ct);
    return store is null ? Results.NotFound() : Results.Ok(store);
})
.WithSummary("Get store by ID");

stores.MapPost("/", async (CreateStoreRequest request, IStoreRepository repo, CancellationToken ct) =>
{
    var store = new Store
    {
        StoreId = request.StoreId,
        StoreName = request.StoreName,
        Timezone = request.Timezone
    };
    var created = await repo.CreateAsync(store, ct);
    return Results.Created($"/api/stores/{created.StoreId}", created);
})
.WithSummary("Create a new store");

stores.MapPut("/{id}", async (string id, UpdateStoreRequest request, IStoreRepository repo, CancellationToken ct) =>
{
    var store = new Store
    {
        StoreId = id,
        StoreName = request.StoreName,
        Timezone = request.Timezone,
        IsActive = request.IsActive
    };
    var updated = await repo.UpdateAsync(store, ct);
    return updated is null ? Results.NotFound() : Results.Ok(updated);
})
.WithSummary("Update a store");

// Processing API
var processing = app.MapGroup("/api/processing").WithTags("Processing");

processing.MapPost("/trigger", async (ProcessingRequest request, EtlOrchestrationService etl, CancellationToken ct) =>
{
    await etl.ProcessStoreAsync(request, ct);
    return Results.Ok(new { message = "Processing completed", storeId = request.StoreId, businessDate = request.BusinessDate });
})
.WithSummary("Trigger ETL processing for a store and date");

app.Run();

public partial class Program { }
