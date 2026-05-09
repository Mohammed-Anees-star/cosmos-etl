# Troubleshooting Guide

## Common Issues

---

### 1. `Failed to connect to PostgreSQL` at startup

**Symptoms:**
```
Npgsql.NpgsqlException: Failed to connect to 127.0.0.1:5432
```

**Causes & Fixes:**
- PostgreSQL is not running → `docker compose up postgres` or `pg_ctl start`
- Wrong credentials in `appsettings.json` → verify `ConnectionStrings:PostgreSql`
- Port conflict → check `netstat -an | grep 5432`
- Database does not exist → auto-migrate creates it; ensure the user has `CREATEDB` privilege

**Quick check:**
```bash
psql -h localhost -U postgres -c "SELECT version();"
```

---

### 2. `CosmosDB: 401 Unauthorized`

**Symptoms:**
```
Microsoft.Azure.Cosmos.CosmosException: Response status code does not indicate success: Unauthorized (401)
```

**Causes & Fixes:**
- Wrong connection string or account key → verify `CosmosDb:ConnectionString`
- Emulator not running → start it: `"C:\Program Files\Azure Cosmos DB Emulator\CosmosDB.Emulator.exe" /NoFirewall`
- Emulator SSL cert not trusted → add to trusted roots or use `HttpClientHandler` with cert bypass (dev only)

**Quick check (emulator):**
```bash
curl -k https://localhost:8081/_explorer/index.html
# Should return the Cosmos Emulator Data Explorer page
```

---

### 3. `ETL Processing: No events read for store X on date Y`

**Symptoms:**
- Audit log shows `EventsRead = 0`
- No sessions or metrics created

**Causes & Fixes:**
- Wrong container name → verify `CosmosDb:ContainerName` matches actual container
- Wrong partition key path → container must be partitioned by `/storeId`
- Date mismatch → events use UTC; verify `EventTimestampUtc` format is ISO 8601 (`o` format)
- Store not active → ensure `IsActive = true` in the `stores` table

**Diagnostic query (PostgreSQL):**
```sql
SELECT * FROM processing_audit_logs
WHERE store_id = 'your-store-id'
ORDER BY started_at_utc DESC
LIMIT 5;
```

---

### 4. `Duplicate session_id` constraint violation

**Symptoms:**
```
23505: duplicate key value violates unique constraint "PK_customer_sessions"
```

**Causes & Fixes:**
- The delete step in idempotency was skipped (e.g., direct DB insert without going through `EtlOrchestrationService`)
- Two concurrent ETL runs for the same store/date → add a distributed lock or check for `Running` status before triggering

**Fix for duplicate on existing run:**
```sql
-- Manually clear the data and re-trigger
DELETE FROM customer_sessions WHERE store_id = 'your-store-id' AND business_date = '2026-05-09';
DELETE FROM session_errors WHERE store_id = 'your-store-id' AND business_date = '2026-05-09';
-- Then re-trigger via API
```

---

### 5. `EF Core migration failed at startup`

**Symptoms:**
```
System.InvalidOperationException: An error occurred while applying migrations
```

**Causes & Fixes:**
- Database user lacks `CREATE TABLE` privilege → grant: `GRANT ALL ON SCHEMA public TO your_user;`
- Migration is targeting wrong database → verify connection string database name
- Migration assembly not found → ensure `EtlService.Infrastructure` is referenced by the startup project

**Manual migration (if auto-migrate is disabled):**
```bash
cd src/EtlService.Infrastructure
dotnet ef database update --startup-project ../EtlService.Api
```

---

### 6. Unit tests fail with `FluentAssertions` version errors

**Symptoms:**
```
Could not load file or assembly 'FluentAssertions, Version=7.0.0.0'
```

**Fix:**
```bash
dotnet restore tests/EtlService.UnitTests
dotnet test tests/EtlService.UnitTests --no-build
```

If version conflicts persist, check transitive dependencies:
```bash
dotnet list tests/EtlService.UnitTests package --include-transitive
```

---

### 7. Integration tests fail with `Docker not available`

**Symptoms:**
```
DotNet.Testcontainers.Exceptions.DockerNotAvailableException
```

**Causes & Fixes:**
- Docker Desktop not running → start Docker Desktop
- Docker socket permission → Linux: `sudo usermod -aG docker $USER && newgrp docker`
- CI environment missing Docker → add Docker-in-Docker service to pipeline definition

---

### 8. `Sessions not being split correctly` (all events in one session)

**Symptoms:**
- One giant session with 10,000+ events
- `DurationSeconds` spans an entire day

**Cause:** Events are not chronologically ordered before grouping, or the gap calculation is wrong.

**Diagnostic:**
```sql
SELECT session_id, total_events, duration_seconds,
       session_start_utc, session_end_utc
FROM customer_sessions
WHERE store_id = 'your-store' AND business_date = '2026-05-09'
ORDER BY total_events DESC
LIMIT 10;
```

**Fix:** Verify events in Cosmos have correct `eventTimestampUtc` values in ISO 8601 format (e.g., `"2026-05-09T10:30:00.000Z"`).

---

### 9. `Worker not running at 02:00 UTC`

**Symptoms:**
- No nightly processing audit logs created
- Worker appears healthy but idle

**Causes & Fixes:**
- Worker is running but `GetNextRunTime()` computed a future run > 24h away → restart the worker process
- System clock drift on the host → verify NTP sync: `timedatectl status`
- Worker process crashed silently → check worker logs:
  ```bash
  journalctl -u cosmos-etl-worker -n 100 --no-pager
  ```

---

### 10. High Cosmos DB RU consumption

**Symptoms:**
- `429 Too Many Requests` from Cosmos during ETL
- RU/s usage spike visible in Azure Monitor

**Causes & Fixes:**
- Missing partition key in query → verify `PartitionKey` is set in `QueryRequestOptions`
- Page size too large → reduce `CosmosDb:PageSize` from 1000 to 100
- Processing too many stores concurrently → switch worker from sequential to parallel with rate limiting

**Monitoring:**
```bash
# Check Azure CLI for recent 429s
az cosmosdb show --name your-cosmos --resource-group your-rg --query "instanceId"
```

---

## Useful Diagnostic Queries

### Processing summary for last 7 days
```sql
SELECT store_id, business_date, status, events_read, sessions_created,
       errors_extracted, started_at_utc, completed_at_utc,
       EXTRACT(EPOCH FROM (completed_at_utc - started_at_utc)) AS duration_seconds
FROM processing_audit_logs
WHERE started_at_utc > NOW() - INTERVAL '7 days'
ORDER BY started_at_utc DESC;
```

### Stores with failed runs today
```sql
SELECT store_id, status, error_message, started_at_utc
FROM processing_audit_logs
WHERE business_date = CURRENT_DATE - 1
  AND status = 'Failed';
```

### Session quality check
```sql
SELECT
    business_date,
    COUNT(*) AS total_sessions,
    AVG(total_events) AS avg_events_per_session,
    AVG(duration_seconds) AS avg_duration_sec,
    SUM(CASE WHEN has_purchase THEN 1 ELSE 0 END)::FLOAT / COUNT(*) * 100 AS conversion_pct
FROM customer_sessions
WHERE business_date >= CURRENT_DATE - 7
GROUP BY business_date
ORDER BY business_date DESC;
```

### Unmatched error events
```sql
SELECT error_type, COUNT(*) AS cnt
FROM session_errors
WHERE session_id = 'unmatched'
GROUP BY error_type
ORDER BY cnt DESC;
```

---

## Log Level Configuration

For debugging, increase verbosity in `appsettings.Development.json`:
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug",
      "EtlService": "Trace",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
}
```

This will log all SQL queries (`EF Core`) and all service method calls (`EtlService.*`).
