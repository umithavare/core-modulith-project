-- BaseProject Database Initialization
-- Creates module-specific schemas and extensions

-- Extensions
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";
CREATE EXTENSION IF NOT EXISTS "pg_trgm";

-- Module Schemas
CREATE SCHEMA IF NOT EXISTS identity;
CREATE SCHEMA IF NOT EXISTS sample;
CREATE SCHEMA IF NOT EXISTS keycloak;

-- Grant permissions
GRANT ALL PRIVILEGES ON SCHEMA identity TO baseproject;
GRANT ALL PRIVILEGES ON SCHEMA sample TO baseproject;
GRANT ALL PRIVILEGES ON SCHEMA keycloak TO baseproject;
