# Architecture Overview

## Clean Architecture Diagram

```
┌─────────────────────────────────────────────────────────────────┐
│                         External World                          │
│             (HTTP Clients, Azure DevOps, Cron)                  │
└────────────────────────────┬────────────────────────────────────┘
                             │
┌────────────────────────────▼────────────────────────────────────┐
│                    Presentation / Entry Points                   │
│  ┌─────────────────────────┐  ┌─────────────────────────────┐  │
│  │    EtlService.Api       │  │    EtlService.Worker        │  │
│  │  (Minimal API / ASP.NET)│  │  (BackgroundService / Host) │  │
│  └────────────┬────────────┘  └──────────────┬──────────────┘  │
└───────────────│───────────────────────────────│─────────────────┘
                │                               │
┌───────────────▼───────────────────────────────▼─────────────────┐
│                     Application Layer                            │
│              EtlService.Application                             │
│  ┌─────────────────────┐  ┌─────────────────────────────────┐  │
│  │   Services          │  │   Interfaces                    │  │
│  │ - EtlOrchestration  │  │ - ICosmosEventReader            │  │
│  │ - SessionBuilder    │  │ - ISessionRepository            │  │
│  │ - ErrorExtractor    │  │ - IErrorRepository              │  │
│  │ - MetricsAggregator │  │ - IMetricsRepository            │  │
│  └─────────────────────┘  │ - IStoreRepository              │  │
│  ┌─────────────────────┐  │ - IProcessingAuditRepository    │  │
│  │   Models/DTOs       │  └─────────────────────────────────┘  │
│  │ - CosmosEvent       │                                        │
│  │ - ProcessingRequest │                                        │
│  │ - StoreDto          │                                        │
│  └─────────────────────┘                                        │
└────────────────────────────────┬────────────────────────────────┘
                                 │ depends on
┌────────────────────────────────▼────────────────────────────────┐
│                       Domain Layer                              │
│                   EtlService.Domain                             │
│  ┌────────────────────────┐  ┌──────────────────────────────┐  │
│  │    Entities            │  │    Enums                     │  │
│  │ - Store                │  │ - ProcessingStatus           │  │
│  │ - CustomerSession      │  └──────────────────────────────┘  │
│  │ - SessionError         │                                     │
│  │ - DailyStoreMetrics    │                                     │
│  │ - ProcessingAuditLog   │                                     │
│  └────────────────────────┘                                     │
└─────────────────────────────────────────────────────────────────┘
                                 ▲
┌────────────────────────────────│────────────────────────────────┐
│                  Infrastructure Layer                           │
│               EtlService.Infrastructure                         │
│  ┌─────────────────────┐  ┌─────────────────────────────────┐  │
│  │   CosmosDB          │  │   PostgreSQL (EF Core)          │  │
│  │ - CosmosEventReader │  │ - EtlDbContext                  │  │
│  │ - CosmosSettings    │  │ - SessionRepository             │  │
│  └─────────────────────┘  │ - ErrorRepository               │  │
│  ┌─────────────────────┐  │ - MetricsRepository             │  │
│  │   DI Extensions     │  │ - StoreRepository               │  │
│  │ - AddInfrastructure │  │ - ProcessingAuditRepository     │  │
│  └─────────────────────┘  └─────────────────────────────────┘  │
└─────────────────────────────────────────────────────────────────┘
```

## Layer Responsibilities

### Domain Layer (`EtlService.Domain`)
- **Purpose**: Core business entities and value objects. Zero external dependencies.
- **Entities**: Define the shape of business data — `Store`, `CustomerSession`, `SessionError`, `DailyStoreMetrics`, `ProcessingAuditLog`.
- **Enums**: `ProcessingStatus` defining the lifecycle of an ETL run.
- **Rules**: No framework dependencies, no database concerns, no serialization.

### Application Layer (`EtlService.Application`)
- **Purpose**: Orchestrates business logic. Depends only on Domain.
- **Services**:
  - `EtlOrchestrationService` — coordinates the full ETL pipeline per store/date.
  - `SessionBuilderService` — groups raw events into sessions using a 30-minute timeout algorithm.
  - `ErrorExtractorService` — identifies error events and links them to sessions.
  - `MetricsAggregatorService` — computes daily KPIs from session data.
- **Interfaces**: Abstractions for all infrastructure (Cosmos, Postgres repositories).
- **Models/DTOs**: `CosmosEvent`, `ProcessingRequest`, `StoreDto` — data transfer objects crossing layer boundaries.

### Infrastructure Layer (`EtlService.Infrastructure`)
- **Purpose**: Implements all external I/O concerns.
- **CosmosDB**: `CosmosEventReader` — streams events using paged queries with partition key optimization.
- **PostgreSQL**: Five EF Core repositories backed by `EtlDbContext` with Fluent API configuration.
- **DI Extension**: `AddInfrastructure()` wires up all dependencies in a single call.

### API Project (`EtlService.Api`)
- **Purpose**: HTTP entry point. Thin — no business logic.
- **Pattern**: ASP.NET Core Minimal API with route groups.
- **Routes**: `/api/stores` (CRUD) and `/api/processing/trigger` (on-demand ETL).
- **Health Check**: `/health` endpoint backed by EF Core DB connectivity.
- **Swagger**: Auto-generated OpenAPI documentation via Swashbuckle.

### Worker Project (`EtlService.Worker`)
- **Purpose**: Scheduled background processing.
- **Pattern**: `BackgroundService` hosted in a .NET Generic Host.
- **Schedule**: Runs nightly at 02:00 UTC, processes all active stores for the previous day.
- **Resilience**: Per-store error isolation — one failed store does not block others.

## Data Flow

```
CosmosDB (retail events)
        │
        │  IAsyncEnumerable<CosmosEvent>  (streamed, paged)
        ▼
EtlOrchestrationService
        │
        ├─► SessionBuilderService ──► ISessionRepository (upsert)
        │         │
        │         └─ Groups events by user/device
        │            Splits by 30-min idle gap
        │            Generates deterministic session IDs (SHA-256)
        │
        ├─► ErrorExtractorService ──► IErrorRepository (insert)
        │         │
        │         └─ Filters error event types
        │            Links errors to session windows
        │
        ├─► MetricsAggregatorService ──► IMetricsRepository (upsert)
        │         │
        │         └─ Computes conversion rate, error rate,
        │            avg duration, unique users
        │
        └─► IProcessingAuditRepository (lifecycle tracking)
```

## Technology Choices

| Technology | Choice | Rationale |
|------------|--------|-----------|
| Runtime | .NET 9 | LTS release, best performance, latest C# features |
| Source DB | Azure Cosmos DB (NoSQL) | Partition-key optimized queries, global distribution |
| Target DB | PostgreSQL 16 | ACID guarantees, efficient bulk deletes, pg_stat for monitoring |
| ORM | EF Core 9 | Fluent API config, `ExecuteDeleteAsync` for bulk ops, migration support |
| Cosmos SDK | Microsoft.Azure.Cosmos 3.43 | Native async streaming, partition key routing |
| API Framework | ASP.NET Core Minimal API | Low ceremony, fast startup, OpenAPI compatible |
| Background Processing | .NET Generic Host + BackgroundService | First-class, testable, DI-integrated |
| DI | Microsoft.Extensions.DependencyInjection | Built-in, zero overhead |
| Logging | Microsoft.Extensions.Logging | Structured, sink-agnostic (pluggable to Seq/App Insights) |
| Testing | xUnit + FluentAssertions | Widely adopted, readable assertions |
| Integration Testing | Testcontainers.PostgreSql | Real DB, no mocking drift |

## Azure Services Used

- **Azure Cosmos DB** — source event store, partitioned by `storeId`
- **Azure Database for PostgreSQL Flexible Server** — target analytics store
- **Azure Container Apps** (recommended deployment target for API + Worker)
- **Azure Key Vault** (recommended for secrets management in production)
- **Azure Monitor / Application Insights** (recommended for structured log ingestion)

## Scaling Considerations

1. **Cosmos DB**: Partitioned by `storeId` — each store's events are co-located. Parallel reads across stores are fully independent.
2. **PostgreSQL**: Composite indexes on `(store_id, business_date)` across all tables. `ExecuteDeleteAsync` uses a single DELETE statement (no row-by-row round trips).
3. **Worker**: The `NightlyProcessingWorker` processes stores sequentially by default. To scale horizontally, distribute store lists across multiple worker instances using a distributed lock (e.g., Azure Blob Lease) or a message queue (Azure Service Bus).
4. **API**: Stateless — horizontally scalable behind a load balancer. EF Core `DbContext` is scoped per request.
5. **Session ID Determinism**: SHA-256 hash of `(storeId, userKey, sessionStart)` ensures idempotent IDs — safe to upsert multiple times without duplication.
