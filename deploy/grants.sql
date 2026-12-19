-- Apply after successful migrations. Do not grant the runtime role schema ownership.
\set ON_ERROR_STOP on
\connect darkvessels
SELECT format('GRANT SELECT, INSERT, UPDATE, DELETE ON TABLE public.%I TO dv_runtime', tablename)
FROM pg_tables WHERE schemaname = 'public' AND tableowner = 'dv_migration'
AND tablename <> '__EFMigrationsHistory'
\gexec
GRANT USAGE ON ALL SEQUENCES IN SCHEMA public TO dv_runtime;
\connect darkvessels_identity
GRANT SELECT ON "AspNetUsers", "AspNetRoles", "AspNetUserRoles", "AspNetUserClaims",
    "AspNetRoleClaims", "AspNetUserLogins", "AspNetUserTokens" TO dv_runtime;
-- Identity may refresh a password hash or update sign-in failure counters.
GRANT UPDATE ON "AspNetUsers" TO dv_runtime;
