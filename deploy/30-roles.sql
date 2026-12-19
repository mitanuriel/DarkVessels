-- Executed once by the PostGIS wrapper after creating the Identity database.
\set ON_ERROR_STOP on
\getenv runtime DV_DB_RUNTIME
\getenv migration DV_DB_MIGRATION
CREATE ROLE dv_runtime LOGIN PASSWORD :'runtime';
CREATE ROLE dv_migration LOGIN PASSWORD :'migration';
REVOKE ALL ON DATABASE darkvessels FROM PUBLIC;
REVOKE ALL ON DATABASE darkvessels_identity FROM PUBLIC;
GRANT CONNECT ON DATABASE darkvessels, darkvessels_identity TO dv_runtime, dv_migration;
\connect darkvessels
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT USAGE, CREATE ON SCHEMA public TO dv_migration;
GRANT USAGE ON SCHEMA public TO dv_runtime;
\connect darkvessels_identity
REVOKE CREATE ON SCHEMA public FROM PUBLIC;
GRANT USAGE, CREATE ON SCHEMA public TO dv_migration;
GRANT USAGE ON SCHEMA public TO dv_runtime;
