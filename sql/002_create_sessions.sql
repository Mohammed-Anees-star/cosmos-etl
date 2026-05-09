-- Migration: 002_create_sessions.sql
-- Creates the customer_sessions table

CREATE TABLE IF NOT EXISTS customer_sessions (
    session_id        VARCHAR(64)  NOT NULL,
    store_id          VARCHAR(50)  NOT NULL,
    user_id           VARCHAR(100),
    email             VARCHAR(256),
    session_start_utc TIMESTAMP    NOT NULL,
    session_end_utc   TIMESTAMP    NOT NULL,
    duration_seconds  INTEGER      NOT NULL DEFAULT 0,
    total_events      INTEGER      NOT NULL DEFAULT 0,
    device_count      INTEGER      NOT NULL DEFAULT 0,
    has_checkout      BOOLEAN      NOT NULL DEFAULT FALSE,
    has_purchase      BOOLEAN      NOT NULL DEFAULT FALSE,
    has_error         BOOLEAN      NOT NULL DEFAULT FALSE,
    business_date     DATE         NOT NULL,
    created_at_utc    TIMESTAMP    NOT NULL,
    CONSTRAINT pk_customer_sessions PRIMARY KEY (session_id)
);

COMMENT ON TABLE customer_sessions IS 'Derived sessions reconstructed from raw Cosmos DB events';
COMMENT ON COLUMN customer_sessions.session_id IS 'Deterministic ID: sess-{SHA256(storeId|userKey|start)[0..16]}';
COMMENT ON COLUMN customer_sessions.user_id IS 'Resolved user identifier (may be backfilled from device mapping)';
COMMENT ON COLUMN customer_sessions.has_purchase IS 'True when CheckoutCompleted event type is in session';
COMMENT ON COLUMN customer_sessions.business_date IS 'UTC calendar date used as ETL partition boundary';
