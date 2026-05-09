-- Migration: 006_create_indexes.sql
-- Creates all performance indexes

-- stores
CREATE INDEX IF NOT EXISTS ix_stores_is_active
    ON stores (is_active);

-- customer_sessions
CREATE INDEX IF NOT EXISTS ix_sessions_store_id
    ON customer_sessions (store_id);

CREATE INDEX IF NOT EXISTS ix_sessions_business_date
    ON customer_sessions (business_date);

CREATE INDEX IF NOT EXISTS ix_sessions_store_date
    ON customer_sessions (store_id, business_date);

-- session_errors
CREATE INDEX IF NOT EXISTS ix_errors_store_id
    ON session_errors (store_id);

CREATE INDEX IF NOT EXISTS ix_errors_session_id
    ON session_errors (session_id);

CREATE INDEX IF NOT EXISTS ix_errors_business_date
    ON session_errors (business_date);

-- daily_store_metrics
CREATE UNIQUE INDEX IF NOT EXISTS ix_metrics_store_date_unique
    ON daily_store_metrics (store_id, business_date);

-- processing_audit_logs
CREATE INDEX IF NOT EXISTS ix_audit_store_date
    ON processing_audit_logs (store_id, business_date);
