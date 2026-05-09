# ETL Processing Flow

## End-to-End Pipeline

```
Trigger (API POST /api/processing/trigger OR NightlyProcessingWorker)
    │
    ▼
EtlOrchestrationService.ProcessStoreAsync(storeId, businessDate)
    │
    ├─[1] Create audit log record (Status = Running)
    │
    ├─[2] DELETE existing sessions for store/date   ┐
    │     DELETE existing errors for store/date      ├─ Idempotency Reset
    │                                               ┘
    ├─[3] READ events from Cosmos DB
    │       └─ IAsyncEnumerable stream (paged, 1000/page)
    │          Query: storeId = @id AND date >= @start AND date < @end
    │
    ├─[4] SessionBuilderService.BuildSessions()
    │       └─ (see Session Building Algorithm below)
    │          → UPSERT customer_sessions
    │
    ├─[5] ErrorExtractorService.ExtractErrors()
    │       └─ (see Error Extraction Logic below)
    │          → INSERT session_errors
    │
    ├─[6] MetricsAggregatorService.Aggregate()
    │       └─ (see Metrics Aggregation below)
    │          → UPSERT daily_store_metrics
    │
    └─[7] Update audit log (Status = Completed | Failed)
```

---

## Session Building Algorithm

### Overview

Raw events in CosmosDB represent individual user actions (clicks, searches, purchases). The session builder groups these into coherent sessions using a **30-minute idle timeout** — the industry-standard web analytics session window.

### Steps

```
Input: List<CosmosEvent> for one store/date

Step 1 — Order events chronologically (ascending EventTimestampUtc)

Step 2 — Build device→user mapping
          For every event with (DeviceId != null AND UserId != null):
              deviceToUser[DeviceId] = UserId
          This handles the backfill case: a user logs in mid-session.

Step 3 — Resolve UserId for each event
          If event.UserId != null → use it
          Else if event.DeviceId in deviceToUser → use mapped userId
          Else → null (anonymous)

Step 4 — Group resolved events by identity key
          Key = ResolvedUserId ?? DeviceId ?? EventId (fallback to event-level isolation)

Step 5 — For each user group, split into sessions:
          Initialize currentBatch = [firstEvent]
          For each subsequent event:
              gap = event.timestamp - previous.timestamp
              If gap > 30 minutes:
                  Emit session from currentBatch
                  Start new currentBatch
              Add event to currentBatch
          Emit final currentBatch as last session

Step 6 — For each session batch, create CustomerSession:
          SessionId = "sess-" + SHA256(storeId|userKey|startTime)[0..16].ToLower()
          (deterministic — same inputs always produce same ID)
```

### Session ID Generation

```csharp
string raw = $"{storeId}|{userKey}|{start:yyyyMMddHHmmss}";
string hash = SHA256(UTF8(raw)).ToHex()[0..16].ToLower();
string sessionId = $"sess-{hash}";
// e.g., "sess-a3f7c912e8b40d21"
```

The deterministic ID ensures that **re-running the ETL for the same data always produces the same session IDs**, enabling safe upserts.

### Session Flags

| Flag | Logic |
|------|-------|
| `HasCheckout` | Event type = `CheckoutStarted` OR `CheckoutCompleted` |
| `HasPurchase` | Event type = `CheckoutCompleted` |
| `HasError` | Any event type ends with `"Error"` |
| `DurationSeconds` | `(SessionEnd - SessionStart).TotalSeconds` |
| `DeviceCount` | Count of distinct `DeviceId` values in session |

---

## Error Extraction Logic

Error events are identified by event type:

**Explicit error types** (case-insensitive match):
- `Error`
- `ApplicationError`
- `PaymentError`
- `CheckoutError`
- `NetworkError`
- `TimeoutError`

**Suffix rule**: Any event type ending in `"Error"` (e.g., `AuthenticationError`, `DatabaseError`).

### Session Matching for Errors

Each error event is linked to a session by:
1. Look up sessions by `UserId` (or `"unknown"` if anonymous)
2. Find the session whose time window `[SessionStart, SessionEnd]` contains the error event's timestamp
3. If no match found, set `SessionId = "unmatched"` (preserves the error record)

### Error Record Fields

```
SessionError {
    SessionId        = matched session ID (or "unmatched")
    StoreId          = from request
    ErrorType        = verbatim EventType from CosmosEvent
    ErrorMessage     = event.Properties["errorMessage"] if present
    SourceEventId    = original CosmosDB EventId
    EventTimestampUtc= when the error occurred
    BusinessDate     = from request
}
```

---

## Metrics Aggregation Formulas

Computed from the full list of `CustomerSession` objects for the store/date:

| Metric | Formula |
|--------|---------|
| `TotalSessions` | `sessions.Count` |
| `UniqueSessions` | `sessions.Count` (same as total — sessions are already deduplicated by ID) |
| `UniqueUsers` | `DISTINCT(UserId ?? Email).Count()` — null sessions excluded |
| `AverageSessionDurationSeconds` | `AVERAGE(DurationSeconds)` rounded to 2 decimal places |
| `TotalCheckouts` | `COUNT WHERE HasCheckout = true` |
| `TotalPurchases` | `COUNT WHERE HasPurchase = true` |
| `TotalErrors` | `COUNT WHERE HasError = true` |
| `ConversionRate` | `(TotalPurchases / TotalSessions) * 100` (%) rounded to 2dp |
| `ErrorRate` | `(TotalErrors / TotalSessions) * 100` (%) rounded to 2dp |

Edge case: if `TotalSessions = 0`, all rates return `0` to avoid division by zero.

---

## Idempotency Guarantees

The pipeline is designed to be **fully re-runnable** without producing duplicate data:

### Delete Before Insert
```
Before processing store S on date D:
  DELETE FROM customer_sessions WHERE store_id = S AND business_date = D
  DELETE FROM session_errors    WHERE store_id = S AND business_date = D
```
This clears any previous run's output, making the subsequent insert a clean slate.

### Deterministic Session IDs
Session IDs are computed from `(storeId, userKey, sessionStart)`. Given identical input events, the same session IDs are always generated. The `UpsertSessionsAsync` implementation uses EF Core's `FindAsync + SetValues` — if the session already exists (from a previous run in the same transaction), it updates rather than inserts.

### Metrics Upsert
`daily_store_metrics` has a UNIQUE constraint on `(store_id, business_date)`. The `MetricsRepository.UpsertDailyMetricsAsync` checks for existence and either inserts or updates.

### Audit Log
Each run creates a **new** audit log row (not upserted). This preserves a complete history of all processing attempts, including failures and reruns. The `GetLatestByStoreAndDateAsync` method returns the most recent entry for dashboards.

### Failure Recovery
If the pipeline fails mid-run:
1. The error is caught in `EtlOrchestrationService`
2. The audit log is updated to `Failed` with the exception message
3. On the next trigger, the delete step clears any partial data before a fresh attempt
4. The previous `Failed` audit record remains as evidence of the failed attempt

---

## Nightly Worker Schedule

```
NightlyProcessingWorker (BackgroundService)
│
│ Runs at 02:00 UTC daily
│ Processes businessDate = UTC yesterday (date.AddDays(-1))
│
├─ For each active store (IsActive = true):
│    └─ ProcessStoreAsync(storeId, yesterday)
│         └─ Per-store try/catch: one store failure does not stop others
│
└─ Log "Nightly ETL processing run completed"
```

**Why 02:00 UTC?** Gives 2 hours of buffer after midnight for any late-arriving events in Cosmos DB (eventual consistency window + replication lag).

**Why yesterday?** Ensures we process a full calendar day's worth of events, not a partial day that's still being written.
