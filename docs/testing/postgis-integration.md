# DarkVessels — Local PostGIS Integration Profile

**Status:** Local spatial, fixture-processor, and persisted-resource-access proofs completed; not a deployment, CI/CD, or Hetzner configuration\
**Trace:** Foundation portions of `AT-SEL-01`, `AT-LIFE-01`, `AT-AUTH-03`, and `AT-AUTH-04`; support for the future `AT-LIVE-03` outcome classification; `DEV-01`, `FND-02`; foundation safety-gate statements 2–4\
**Purpose:** Keep the real spatial-database check explicit and disposable while ordinary development remains offline and fast.

## What this proof covers

The profile proves one narrow infrastructure boundary:

1. A known `selection-valid-s1`-shaped WGS84 polygon can be saved to real PostgreSQL/PostGIS.
2. Its owner, organisation, inclusive dates, requested collection, SRID `4326`, longitude/latitude coordinates, and topology can be reloaded correctly.
3. One queued deterministic `fixture` / `no_data` investigation can be processed, persisted as `NoData` with timestamps and a safe code, then ignored by a second sequential processor call.
4. Three seeded selections prove buyer-own visibility, analyst same-organisation visibility, cross-organisation non-disclosure, and no platform-operator access to customer selections.

It does **not** yet prove authentication/session claims, authenticated submission, GeoJSON input validation, request bounds, review UI, migrations, a hosted Worker Service, concurrent/atomic work claiming, live-provider behaviour, or full acceptance behaviour.

## Deliberate runtime boundary

- [`compose.test.yml`](../../compose.test.yml) defines one disposable `postgis` service under the explicit `integration` profile.
- The service binds only to `127.0.0.1:54329`; it is not a public or server deployment profile.
- It uses the official `postgis/postgis:17-3.6` image. The locally verified image resolved to `sha256:1ac10b2551ba84ae05db8e7da477afcd0a3fede99bcb7705da2ee157390cb095` on the first proof run.
- The image currently needs `linux/amd64`. `compose.test.yml` declares that platform so Apple Silicon/Colima can use local emulation. The run proves correctness only; it is not performance evidence.
- The database name and host are checked by the test before connecting. It refuses any database other than `darkvessels_test` and any host other than `127.0.0.1` or `localhost`.
- The test profile contains only disposable local test credentials. They are not application, live-provider, server, or user credentials and must never be reused outside this isolated profile.

The current proof uses `EnsureCreatedAsync` for the early persistence model. Once the application schema stabilises, a migration-based test setup will replace it; no claim is made that migrations exist today.

## Commands

The ordinary suite needs neither Docker nor a database connection. It runs the PostGIS test as skipped:

```sh
dotnet test DarkVessels.sln --no-restore
```

Run the real spatial check only when intentionally requested:

```sh
docker compose -f compose.test.yml --profile integration up -d --wait
export DARKVESSELS_POSTGIS_CONNECTION='<dedicated loopback connection matching compose.test.yml>'
dotnet test tests/DarkVessels.Infrastructure.IntegrationTests/DarkVessels.Infrastructure.IntegrationTests.csproj --no-restore --filter 'Category=PostGIS'
docker compose -f compose.test.yml --profile integration down
```

The connection string is local-only and must use the disposable profile's database, user, and password. It is intentionally supplied through the environment rather than being embedded in test source.

## Implementation boundary

`DarkVessels.Infrastructure` contains the EF Core/PostGIS persistence entities, mapping, deliberately small fixture processor, and server-side selection-read filter. `DarkVessels.Domain` does not reference EF Core, Npgsql, or NetTopologySuite. This preserves a small seam: later domain GeoJSON/AOI validation can remain independently testable while infrastructure owns spatial storage.

## Evidence and limitations

The tested spatial round trip, fixture-processor outcome, persisted-resource filters, intentional red states, ordinary-suite skips, image architecture issue, and teardown are recorded in [`LOG-2026-11-02-09`](../thesis/logbook.md#log-2026-11-02-09--real-postgis-aoi-persistence-proven-with-an-explicit-local-profile), [`LOG-2026-11-03-01`](../thesis/logbook.md#log-2026-11-03-01--fixture-processor-persists-a-deterministic-no_data-outcome), and [`LOG-2026-11-03-02`](../thesis/logbook.md#log-2026-11-03-02--persisted-access-proof-completes-the-net-foundation-safety-gate). This document is a local test-runbook only. CI/CD workflow YAML, deployment Compose/Dockerfiles, reverse proxy/TLS, secrets provisioning, and Hetzner work are deliberately deferred for an owner-present later phase.
