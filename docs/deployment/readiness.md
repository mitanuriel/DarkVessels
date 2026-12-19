# Dark Vessels deployment readiness · 19 December 2026

DEV-11 / QR-13 / DV-DEP-01. Starting point `42fbf34` on develop. This is the local preparation record for the academic demo. Target VM date 23 December. No release or remote deployment is implied.

## Architecture and boundaries

```text
Browser → domain / HTTPS → proposed host Caddy → 127.0.0.1:5055 → Razor Pages
                                                                  │
                         Worker → internal PostgreSQL/PostGIS ←──┘
                                     ├─ darkvessels
                                     └─ darkvessels_identity
```

[Compose](../../compose.yml) builds Web, Worker, the operational Migrator and a [PostGIS 17-3.6 wrapper](../../docker/postgis/Dockerfile) pinned to linux/amd64. Use an x86-64 VM and test the release images on amd64. Keep PostgreSQL private. Retain the database and Data Protection volumes across upgrades. Both databases share a server. Back up both independently of the VM and secure the key ring. Resource limits total 1,664 MiB for running services plus 256 MiB during operational migration. These are limits, not workload measurements.

[CI](../../.github/workflows/ci.yml) verifies builds, tests, disposable PostGIS and container health. It does not publish or deploy images. The [runtime guide](../architecture/containerized-runtime.md) describes the local fixture smoke test. Use a separate Compose project and fresh volumes for rehearsal. Never run disposable cleanup against persistent data.

## Identity decision and evidence

[Database initialization](../../docker/postgis/init-identity-database.sql) creates the Identity database on fresh storage. The [operational Migrator](../../src/DarkVessels.Migrator/Program.cs) only handles the operational schema. The [fixture seeder](../../src/DarkVessels.Web/Identity/FixtureIdentitySeeder.cs) calls EnsureCreated and creates demonstration accounts. Disabling it on a blank database leaves Identity without tables.

The draft [initial migration](../../src/DarkVessels.Web/Identity/Migrations/) and [model test](../../tests/DarkVessels.Web.IntegrationTests/IdentityMigrationTests.cs) establish an independent PostgreSQL schema. The test checks migration discovery and snapshot drift. A separate local PostgreSQL smoke applied MigrateAsync to an empty isolated database, checked zero users and roles, inserted a synthetic user, reopened the context, applied migrations again and checked the same user and no pending migrations. The smoke did not test a browser login.

**Do not apply this initial migration blindly to existing EnsureCreated databases.** Existing tables may lack migration history. Preserve them and test a reviewed upgrade on a restored copy before adoption. Do not mark the baseline applied without schema verification. The draft has no automatic startup hook. Do not disable fixture seeding and assume accounts will exist.

## Readiness checklist

- [x] 19 Dec · Inspect [application startup](../../src/DarkVessels.Web/Program.cs), local tools, Compose, branch differences and CI. Record the deployment topology, migration gap and test boundaries. Include the develop operational migration AddSelectedTileCloud in release review.
- [ ] 20 Dec · Prepare a separate production profile, secret-free example and explicit one-shot Identity maintenance step. Fail closed on missing configuration. Separate migration and runtime database privileges. Keep demo registration and shared fixture credentials out of public access. Agree how exam users receive access. Test a fresh start, repeat, invalid connection, login and denial. Keep Copernicus disabled.
- [ ] 20 Dec · Prepare TLS, trusted proxy settings and secure cookies. Validate the public hostname, forwarded scheme and redirects. Keep the web port loopback-only.
- [ ] 21 Dec · Prepare versioned amd64 publication, approval-controlled deployment, host setup, encrypted off-host backups and rollback. Record previous image digests and recovery steps for incompatible schema changes.
- [ ] 22 Dec · Rehearse on isolated storage with PostgreSQL 17 and verified images. Migrate both databases, confirm login, a fixture order, worker heartbeat and both health endpoints. Replace containers and verify account, key and order retention. Restore into new storage and repeat. Record timings and screenshots. Stop if these checks fail.
- [ ] 23 Dec · After owner approval and capacity check, provision the VM, restrict administrative access, configure DNS and TLS and repeat the rehearsal checks remotely. Capture evidence without secrets.

Aim to freeze functionality on 27 December and submit by 29 December. Reserve 30 December through 2 January for holidays. Keep the demo available for the 21 January exam.

## References

[Technical plan](../../specs/active/plan.md) · [Task backlog](../../specs/active/tasks.md) · [Traceability](../testing/traceability.md) · [PostGIS test isolation](../testing/postgis-integration.md) · [Local evidence](../thesis/logbook.md) · [EF Core migrations](https://learn.microsoft.com/en-us/ef/core/managing-schemas/migrations/) · [Hetzner billing](https://docs.hetzner.com/cloud/billing/faq/)
