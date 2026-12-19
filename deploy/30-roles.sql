-- Executed once by the PostGIS wrapper after creating the Identity database.
\set ON_ERROR_STOP on
CREATE ROLE dv_runtime LOGIN;
CREATE ROLE dv_migration LOGIN;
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
