-- Migration: 001_create_stores.sql
-- Creates the stores reference table

CREATE TABLE IF NOT EXISTS stores (
    store_id       VARCHAR(50)  NOT NULL,
    store_name     VARCHAR(200) NOT NULL,
    timezone       VARCHAR(100) NOT NULL DEFAULT 'UTC',
    is_active      BOOLEAN      NOT NULL DEFAULT TRUE,
    created_at_utc TIMESTAMP    NOT NULL,
    modified_at_utc TIMESTAMP   NOT NULL,
    CONSTRAINT pk_stores PRIMARY KEY (store_id)
);

COMMENT ON TABLE stores IS 'Reference table for retail store configurations';
COMMENT ON COLUMN stores.store_id IS 'Business key — matches the storeId partition key in Cosmos DB';
COMMENT ON COLUMN stores.timezone IS 'IANA timezone identifier, e.g. America/New_York';
COMMENT ON COLUMN stores.is_active IS 'When false, store is excluded from nightly ETL processing';
