# Database Schema

All tables reside in the default `public` schema in PostgreSQL.

---

## Table: `stores`

Primary reference table for retail store configurations.

| Column | Type | Nullable | Default | Notes |
|--------|------|----------|---------|-------|
| `store_id` | `VARCHAR(50)` | NOT NULL | — | Primary key |
| `store_name` | `VARCHAR(200)` | NOT NULL | — | Human-readable name |
| `timezone` | `VARCHAR(100)` | NOT NULL | `'UTC'` | IANA timezone identifier |
| `is_active` | `BOOLEAN` | NOT NULL | `true` | Soft-disable switch |
| `created_at_utc` | `TIMESTAMP` | NOT NULL | — | Record creation timestamp |
| `modified_at_utc` | `TIMESTAMP` | NOT NULL | — | Last update timestamp |

**Indexes:**
- `PRIMARY KEY (store_id)`
- `ix_stores_is_active` on `(is_active)` — accelerates active store filtering in the worker

---

## Table: `customer_sessions`

One row per reconstructed customer session. Sessions are derived from raw CosmosDB events.

| Column | Type | Nullable | Default | Notes |
|--------|------|----------|---------|-------|
| `session_id` | `VARCHAR(64)` | NOT NULL | — | Primary key; deterministic SHA-256 hash |
| `store_id` | `VARCHAR(50)` | NOT NULL | — | FK reference (logical) to `stores` |
| `user_id` | `VARCHAR(100)` | NULL | — | Resolved user identifier |
| `email` | `VARCHAR(256)` | NULL | — | User email (first seen in session) |
| `session_start_utc` | `TIMESTAMP` | NOT NULL | — | First event timestamp in session |
| `session_end_utc` | `TIMESTAMP` | NOT NULL | — | Last event timestamp in session |
| `duration_seconds` | `INTEGER` | NOT NULL | — | `session_end - session_start` in seconds |
| `total_events` | `INTEGER` | NOT NULL | — | Count of events in this session |
| `device_count` | `INTEGER` | NOT NULL | — | Distinct device IDs seen in session |
| `has_checkout` | `BOOLEAN` | NOT NULL | — | True if CheckoutStarted or CheckoutCompleted seen |
| `has_purchase` | `BOOLEAN` | NOT NULL | — | True if CheckoutCompleted seen |
| `has_error` | `BOOLEAN` | NOT NULL | — | True if any error event type seen |
| `business_date` | `DATE` | NOT NULL | — | Calendar date (partition key for ETL) |
| `created_at_utc` | `TIMESTAMP` | NOT NULL | — | ETL insertion timestamp |

**Indexes:**
- `PRIMARY KEY (session_id)`
- `ix_sessions_store_id` on `(store_id)`
- `ix_sessions_business_date` on `(business_date)`
- `ix_sessions_store_date` on `(store_id, business_date)` — most common query pattern

---

## Table: `session_errors`

One row per error event extracted from CosmosDB. Links back to the session window.

| Column | Type | Nullable | Default | Notes |
|--------|------|----------|---------|-------|
| `id` | `BIGINT` | NOT NULL | IDENTITY | Surrogate primary key |
| `session_id` | `VARCHAR(64)` | NOT NULL | — | Matched session (or `'unmatched'`) |
| `store_id` | `VARCHAR(50)` | NOT NULL | — | Logical FK to `stores` |
| `error_type` | `VARCHAR(100)` | NOT NULL | — | Verbatim event type from Cosmos |
| `error_message` | `VARCHAR(2000)` | NULL | — | From event `properties.errorMessage` |
| `source_event_id` | `VARCHAR(100)` | NOT NULL | — | Original Cosmos event ID |
| `event_timestamp_utc` | `TIMESTAMP` | NOT NULL | — | When the error occurred |
| `business_date` | `DATE` | NOT NULL | — | Calendar date partition |
| `created_at_utc` | `TIMESTAMP` | NOT NULL | — | ETL insertion timestamp |

**Indexes:**
- `PRIMARY KEY (id)`
- `ix_errors_store_id` on `(store_id)`
- `ix_errors_session_id` on `(session_id)`
- `ix_errors_business_date` on `(business_date)`

---

## Table: `daily_store_metrics`

One row per store per business date. Aggregated KPIs computed from sessions.

| Column | Type | Nullable | Default | Notes |
|--------|------|----------|---------|-------|
| `id` | `BIGINT` | NOT NULL | IDENTITY | Surrogate primary key |
| `store_id` | `VARCHAR(50)` | NOT NULL | — | Logical FK to `stores` |
| `business_date` | `DATE` | NOT NULL | — | Calendar date |
| `total_sessions` | `INTEGER` | NOT NULL | — | Total session count |
| `unique_sessions` | `INTEGER` | NOT NULL | — | Deduplicated session count |
| `unique_users` | `INTEGER` | NOT NULL | — | Distinct userId/email count |
| `avg_session_duration_seconds` | `DOUBLE PRECISION` | NOT NULL | — | Mean session length |
| `total_checkouts` | `INTEGER` | NOT NULL | — | Sessions with `has_checkout = true` |
| `total_purchases` | `INTEGER` | NOT NULL | — | Sessions with `has_purchase = true` |
| `total_errors` | `INTEGER` | NOT NULL | — | Sessions with `has_error = true` |
| `conversion_rate` | `DOUBLE PRECISION` | NOT NULL | — | `(purchases / sessions) * 100` |
| `error_rate` | `DOUBLE PRECISION` | NOT NULL | — | `(error_sessions / sessions) * 100` |
| `created_at_utc` | `TIMESTAMP` | NOT NULL | — | First ETL write |
| `modified_at_utc` | `TIMESTAMP` | NOT NULL | — | Latest ETL update |

**Indexes:**
- `PRIMARY KEY (id)`
- `ix_metrics_store_date_unique` UNIQUE on `(store_id, business_date)` — ensures one metrics row per store/day

---

## Table: `processing_audit_logs`

Audit trail of every ETL run attempt (one per invocation).

| Column | Type | Nullable | Default | Notes |
|--------|------|----------|---------|-------|
| `id` | `BIGINT` | NOT NULL | IDENTITY | Surrogate primary key |
| `store_id` | `VARCHAR(50)` | NOT NULL | — | Target store |
| `business_date` | `DATE` | NOT NULL | — | Date being processed |
| `status` | `VARCHAR(50)` | NOT NULL | — | `Pending`, `Running`, `Completed`, `Failed` |
| `events_read` | `INTEGER` | NOT NULL | — | Total events fetched from Cosmos |
| `sessions_created` | `INTEGER` | NOT NULL | — | Sessions written to PostgreSQL |
| `errors_extracted` | `INTEGER` | NOT NULL | — | Error records written |
| `error_message` | `VARCHAR(4000)` | NULL | — | Exception message on failure |
| `started_at_utc` | `TIMESTAMP` | NOT NULL | — | Run start time |
| `completed_at_utc` | `TIMESTAMP` | NULL | — | Run end time (null while running) |
| `created_at_utc` | `TIMESTAMP` | NOT NULL | — | Row creation timestamp |

**Indexes:**
- `PRIMARY KEY (id)`
- `ix_audit_store_date` on `(store_id, business_date)` — look up history per store/day

---

## Relationships

```
stores (store_id PK)
    │ logical FK (not enforced — ETL inserts independently)
    ├──── customer_sessions (store_id)
    ├──── session_errors (store_id)
    ├──── daily_store_metrics (store_id)
    └──── processing_audit_logs (store_id)

customer_sessions (session_id PK)
    │ logical FK
    └──── session_errors (session_id)
```

Foreign keys are intentionally **logical, not enforced** at the database level to:
1. Allow ETL to insert without FK constraint failures during partial runs
2. Avoid cascading delete complications during idempotent reprocessing
3. Preserve maximum insert throughput for bulk operations

---

## Index Strategy

| Table | Index | Rationale |
|-------|-------|-----------|
| `stores` | `is_active` | Worker filters by active stores on every run |
| `customer_sessions` | `(store_id, business_date)` | Primary ETL query filter and delete scope |
| `session_errors` | `store_id`, `session_id`, `business_date` | Delete scope + session join |
| `daily_store_metrics` | UNIQUE `(store_id, business_date)` | Enforces one-row-per-day, enables upsert |
| `processing_audit_logs` | `(store_id, business_date)` | History lookup per store/day |

---

## Data Retention Considerations

- **`customer_sessions`**: High volume. Consider partitioning by `business_date` at 90+ days scale. Archive partitions older than 2 years to cold storage (Azure Blob).
- **`session_errors`**: Moderate volume. Retain 90 days for operational debugging.
- **`daily_store_metrics`**: Low volume (1 row/store/day). Retain indefinitely as historical KPI series.
- **`processing_audit_logs`**: Low volume. Retain 30 days for operational audit. Prune with a scheduled job or pg_cron.
- All `TIMESTAMP` columns store UTC — no timezone conversion needed at query time.
