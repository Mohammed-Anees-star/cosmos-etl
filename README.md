# CosmosDB → PostgreSQL ETL Processing System

[![Build Status](https://dev.azure.com/your-org/cosmos-etl/_apis/build/status/cosmos-etl?branchName=main)](https://dev.azure.com/your-org/cosmos-etl)
[![Coverage](https://img.shields.io/badge/coverage-85%25-brightgreen)](https://dev.azure.com/your-org/cosmos-etl)
[![.NET 9](https://img.shields.io/badge/.NET-9.0-purple)](https://dotnet.microsoft.com/en-us/download/dotnet/9.0)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)

An enterprise-grade ETL pipeline that reads raw customer event streams from **Azure Cosmos DB**, reconstructs customer sessions, extracts error events, computes daily store metrics, and persists everything to **PostgreSQL** — with full idempotency, audit logging, and a scheduled nightly worker.

---

## Business Scenario

A retail platform captures every customer interaction (page views, searches, add-to-cart, checkouts, errors) as raw events in Cosmos DB. This system transforms those events into:

- **Customer Sessions** — coherent browsing/purchase sessions grouped by user identity and idle-timeout
- **Session Errors** — error events extracted and linked to the session where they occurred
- **Daily Store Metrics** — aggregated KPIs: conversion rate, error rate, average session duration, unique users

This enables analytics dashboards, operations alerting, and business reporting on top of structured PostgreSQL data.

---

## Architecture Overview

```
┌─────────────────────────────────────────────────────────────────┐
│                         External World                          │
│            (HTTP Clients, Azure DevOps, Cron at 02:00 UTC)     │
└────────────────────────┬──────────────────────────┬────────────┘
                         │                          │
               ┌─────────▼──────────┐  ┌───────────▼──────────┐
               │  EtlService.Api    │  │  EtlService.Worker   │
               │  (Minimal API)     │  │  (BackgroundService) │
               └─────────┬──────────┘  └───────────┬──────────┘
                         │                          │
               ┌─────────▼──────────────────────────▼──────────┐
               │            EtlService.Application              │
               │  EtlOrchestrationService                       │
               │  SessionBuilderService   ErrorExtractorService │
               │  MetricsAggregatorService                      │
               └──────────────────┬─────────────────────────────┘
                                  │
               ┌──────────────────▼──────────────────────────────┐
               │          EtlService.Infrastructure               │
               │  CosmosEventReader    SessionRepository          │
               │  ErrorRepository      MetricsRepository         │
               │  StoreRepository      AuditRepository           │
               └──────┬───────────────────────────┬──────────────┘
                      │                           │
            ┌─────────▼──────┐         ┌──────────▼───────────┐
            │  Azure Cosmos  │         │     PostgreSQL        │
            │  DB (source)   │         │  (derived analytics) │
            └────────────────┘         └──────────────────────┘
```

---

## Technology Stack

| Layer | Technology | Version |
|-------|-----------|---------|
| Runtime | .NET | 9.0 |
| Source DB | Azure Cosmos DB | SDK 3.43 |
| Target DB | PostgreSQL | 16+ |
| ORM | Entity Framework Core | 9.0 |
| PG Driver | Npgsql | 9.0 |
| API | ASP.NET Core Minimal API | 9.0 |
| Worker | .NET Generic Host + BackgroundService | 9.0 |
| Documentation | Swashbuckle / OpenAPI | 7.3 |
| Unit Tests | xUnit + FluentAssertions | 2.9 / 7.0 |
| Integration Tests | xUnit + Testcontainers | 2.9 / 4.4 |
| CI/CD | Azure DevOps Pipelines | YAML |

---

## Folder Structure

```
cosmos-etl/
├── CosmosEtl.sln
├── README.md
├── azure-pipelines.yml
├── .gitignore
├── .env.example
├── appsettings.example.json
│
├── src/
│   ├── EtlService.Domain/              # Business entities & enums (no dependencies)
│   │   ├── Entities/
│   │   │   ├── Store.cs
│   │   │   ├── CustomerSession.cs
│   │   │   ├── SessionError.cs
│   │   │   ├── DailyStoreMetrics.cs
│   │   │   └── ProcessingAuditLog.cs
│   │   └── Enums/
│   │       └── ProcessingStatus.cs
│   │
│   ├── EtlService.Application/         # Business logic & interfaces
│   │   ├── Interfaces/
│   │   │   ├── ICosmosEventReader.cs
│   │   │   ├── ISessionRepository.cs
│   │   │   ├── IErrorRepository.cs
│   │   │   ├── IMetricsRepository.cs
│   │   │   ├── IStoreRepository.cs
│   │   │   └── IProcessingAuditRepository.cs
│   │   ├── Models/
│   │   │   ├── CosmosEvent.cs
│   │   │   ├── StoreDto.cs
│   │   │   └── ProcessingRequest.cs
│   │   └── Services/
│   │       ├── EtlOrchestrationService.cs
│   │       ├── SessionBuilderService.cs
│   │       ├── ErrorExtractorService.cs
│   │       └── MetricsAggregatorService.cs
│   │
│   ├── EtlService.Infrastructure/      # EF Core, Cosmos SDK, repositories
│   │   ├── Cosmos/
│   │   │   ├── CosmosEventReader.cs
│   │   │   └── CosmosSettings.cs
│   │   ├── Persistence/
│   │   │   ├── EtlDbContext.cs
│   │   │   └── Configurations/
│   │   │       ├── StoreConfiguration.cs
│   │   │       ├── CustomerSessionConfiguration.cs
│   │   │       ├── SessionErrorConfiguration.cs
│   │   │       ├── DailyStoreMetricsConfiguration.cs
│   │   │       └── ProcessingAuditLogConfiguration.cs
│   │   ├── Repositories/
│   │   │   ├── SessionRepository.cs
│   │   │   ├── ErrorRepository.cs
│   │   │   ├── MetricsRepository.cs
│   │   │   ├── StoreRepository.cs
│   │   │   └── ProcessingAuditRepository.cs
│   │   └── Extensions/
│   │       └── InfrastructureServiceExtensions.cs
│   │
│   ├── EtlService.Api/                 # ASP.NET Core Minimal API
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   └── appsettings.Development.json
│   │
│   └── EtlService.Worker/              # Nightly background worker
│       ├── Program.cs
│       ├── NightlyProcessingWorker.cs
│       └── appsettings.json
│
├── tests/
│   ├── EtlService.UnitTests/
│   │   └── Services/
│   │       ├── SessionBuilderServiceTests.cs
│   │       ├── MetricsAggregatorServiceTests.cs
│   │       └── ErrorExtractorServiceTests.cs
│   │
│   └── EtlService.IntegrationTests/
│       ├── TestWebApplicationFactory.cs
│       ├── StoreApiIntegrationTests.cs
│       └── SessionIdempotencyTests.cs
│
├── docs/
│   ├── architecture.md
│   ├── database-schema.md
│   ├── processing-flow.md
│   ├── assumptions.md
│   ├── troubleshooting.md
│   └── sample-events.json
│
└── sql/
    ├── 001_create_stores.sql
    ├── 002_create_sessions.sql
    ├── 003_create_errors.sql
    ├── 004_create_metrics.sql
    ├── 005_create_audit_logs.sql
    └── 006_create_indexes.sql
```

---

## Prerequisites

| Tool | Version | Install |
|------|---------|---------|
| .NET SDK | 9.x | https://dotnet.microsoft.com/download/dotnet/9 |
| Docker Desktop | 4.x | https://www.docker.com/products/docker-desktop |
| PostgreSQL | 14+ | Via Docker or native |
| Azure Cosmos Emulator | Latest | https://aka.ms/cosmosdb-emulator |
| Git | Any | https://git-scm.com |

---

## Quick Start (5 Steps)

```bash
# 1. Clone the repository
git clone https://github.com/your-org/cosmos-etl.git
cd cosmos-etl

# 2. Start PostgreSQL via Docker
docker run -d --name cosmos-etl-postgres \
  -e POSTGRES_DB=cosmos_etl \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -p 5432:5432 \
  postgres:16

# 3. Start the Azure Cosmos DB Emulator (Windows/Linux/Docker)
# See "Detailed Setup" section below

# 4. Run the API (auto-migrates the database)
dotnet run --project src/EtlService.Api

# 5. Open Swagger UI
# http://localhost:5000/swagger
```

---

## Detailed Setup

### PostgreSQL Setup

Using Docker (recommended for local dev):
```bash
docker run -d --name cosmos-etl-postgres \
  -e POSTGRES_DB=cosmos_etl \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=postgres \
  -p 5432:5432 \
  postgres:16
```

The API automatically runs EF Core migrations on startup — no manual schema setup required.

To run SQL scripts manually (for reference):
```bash
psql -h localhost -U postgres -d cosmos_etl -f sql/001_create_stores.sql
psql -h localhost -U postgres -d cosmos_etl -f sql/002_create_sessions.sql
# ... (run in order 001 through 006)
```

### Cosmos DB Emulator Setup

**Windows:**
```powershell
# Install from https://aka.ms/cosmosdb-emulator
# Or via winget:
winget install Microsoft.AzureCosmosEmulator
# Start:
"C:\Program Files\Azure Cosmos DB Emulator\CosmosDB.Emulator.exe" /NoFirewall
```

**Docker:**
```bash
docker run -d \
  -p 8081:8081 -p 10251:10251 -p 10252:10252 -p 10253:10253 -p 10254:10254 \
  -m 3g --cpus=2 \
  --name cosmos-emulator \
  mcr.microsoft.com/cosmosdb/linux/azure-cosmos-emulator:latest
```

After starting, create the database and container:
1. Navigate to `https://localhost:8081/_explorer/index.html`
2. Create Database: `RetailEvents`
3. Create Container: `CustomerEvents`, partition key: `/storeId`

### Configuration

Copy the example config and update with your values:
```bash
cp appsettings.example.json src/EtlService.Api/appsettings.Local.json
# Edit appsettings.Local.json with your connection strings
```

Or use environment variables:
```bash
cp .env.example .env
# Edit .env
```

---

## Running the API

```bash
dotnet run --project src/EtlService.Api
# API: http://localhost:5000
# Swagger: http://localhost:5000/swagger
# Health: http://localhost:5000/health
```

## Running the Worker

```bash
dotnet run --project src/EtlService.Worker
# Waits until 02:00 UTC, then processes all active stores for the previous day
```

## Running Tests

### Unit Tests (no external dependencies)
```bash
dotnet test tests/EtlService.UnitTests
# Expected: ~16 tests, all pass, <5 seconds
```

### Integration Tests (requires Docker)
```bash
dotnet test tests/EtlService.IntegrationTests
# Testcontainers spins up PostgreSQL automatically
# Expected: ~7 tests, all pass, ~30-60 seconds (first run downloads postgres:16 image)
```

### All Tests
```bash
dotnet test CosmosEtl.sln
```

---

## API Documentation

### Base URL
`http://localhost:5000`

### Stores API

#### List all stores
```bash
curl -X GET http://localhost:5000/api/stores
```

#### Get store by ID
```bash
curl -X GET http://localhost:5000/api/stores/store-001
```

#### Create a store
```bash
curl -X POST http://localhost:5000/api/stores \
  -H "Content-Type: application/json" \
  -d '{
    "storeId": "store-001",
    "storeName": "Downtown Flagship",
    "timezone": "America/New_York"
  }'
```

#### Update a store
```bash
curl -X PUT http://localhost:5000/api/stores/store-001 \
  -H "Content-Type: application/json" \
  -d '{
    "storeName": "Downtown Flagship Store",
    "timezone": "America/Chicago",
    "isActive": true
  }'
```

### Processing API

#### Trigger ETL for a store and date
```bash
curl -X POST http://localhost:5000/api/processing/trigger \
  -H "Content-Type: application/json" \
  -d '{
    "storeId": "store-001",
    "businessDate": "2026-05-09T00:00:00Z",
    "forceReprocess": false
  }'
```

**Response:**
```json
{
  "message": "Processing completed",
  "storeId": "store-001",
  "businessDate": "2026-05-09T00:00:00Z"
}
```

### Health Check
```bash
curl http://localhost:5000/health
# Returns: "Healthy"
```

---

## ETL Processing Flow

```
Trigger
  └─[1] Create audit log (Running)
  └─[2] DELETE existing sessions/errors for store+date  ← idempotency
  └─[3] READ events from Cosmos DB (IAsyncEnumerable stream)
  └─[4] Build sessions (30-min timeout algorithm)
          → Group by user/device identity
          → Split on idle gaps > 30 minutes
          → Generate deterministic session IDs (SHA-256)
          → UPSERT customer_sessions
  └─[5] Extract errors (event type filter + suffix rule)
          → Link to session time windows
          → INSERT session_errors
  └─[6] Aggregate daily metrics
          → Conversion rate, error rate, avg duration
          → UPSERT daily_store_metrics
  └─[7] Update audit log (Completed | Failed)
```

---

## Idempotency

The pipeline is fully re-runnable. Given the same input events, it always produces the same output:

1. **Delete before insert**: All sessions and errors for the `(storeId, businessDate)` scope are deleted before each run.
2. **Deterministic session IDs**: `SHA-256(storeId|userKey|sessionStart)` produces the same ID for the same event grouping.
3. **Upsert on metrics**: `daily_store_metrics` uses a UNIQUE constraint on `(store_id, business_date)` — safe to insert or update.

---

## CI/CD Pipeline

The `azure-pipelines.yml` defines three stages:

| Stage | Trigger | Steps |
|-------|---------|-------|
| **Build** | All branches | restore → build → publish artifacts |
| **Test** | After Build | unit tests + integration tests (PostgreSQL service container) |
| **Deploy Dev** | `develop` branch | deploys API + Worker artifacts to development environment |

---

## Configuration Reference

| Key | Default | Description |
|-----|---------|-------------|
| `ConnectionStrings:PostgreSql` | `localhost:5432/cosmos_etl` | PostgreSQL connection string |
| `CosmosDb:ConnectionString` | Emulator string | Cosmos DB account endpoint + key |
| `CosmosDb:DatabaseName` | `RetailEvents` | Cosmos database name |
| `CosmosDb:ContainerName` | `CustomerEvents` | Cosmos container name |
| `CosmosDb:PageSize` | `1000` | Events per Cosmos page (max 1000) |

---

## Future Enhancements

- [ ] **Timezone-aware business date** — use `Store.Timezone` to compute the business date in the store's local time instead of UTC
- [ ] **Async processing trigger** — return a job ID from `POST /trigger` and add `GET /jobs/{id}` for status polling
- [ ] **Distributed locking** — Azure Blob Lease or Redis to prevent concurrent runs for the same store/date
- [ ] **Cross-device identity resolution** — identity graph to merge sessions across devices for the same user
- [ ] **EF Core migrations** — generate and manage database migrations with `dotnet ef migrations add`
- [ ] **Azure Application Insights** — structured telemetry integration via `AddApplicationInsightsTelemetry`
- [ ] **Prometheus metrics endpoint** — expose processing counters for Grafana dashboards
- [ ] **Rate limiting on API** — protect `POST /trigger` from abuse
- [ ] **Authentication** — Azure AD / OAuth2 via `Microsoft.AspNetCore.Authentication.JwtBearer`
- [ ] **Parallel store processing in Worker** — `Parallel.ForEachAsync` with bounded concurrency + distributed lock

---

## Contributing

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/your-feature`
3. Write tests for your changes
4. Ensure all tests pass: `dotnet test CosmosEtl.sln`
5. Submit a pull request targeting `develop`

### Code Style
- Follow existing naming conventions (snake_case for DB columns, PascalCase for C#)
- All public methods must have XML documentation comments
- New services must have corresponding unit tests

### Commit Message Format
```
type(scope): short description

Examples:
feat(session-builder): add configurable timeout per store
fix(cosmos-reader): handle 429 with exponential backoff
test(metrics): add edge case for zero-session stores
```
