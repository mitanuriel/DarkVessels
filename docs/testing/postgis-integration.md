# DarkVessels — Local PostGIS Integration Profile

**Status:** First local spatial persistence proof completed on 2 November 2026; not a deployment, CI/CD, or Hetzner configuration\
**Trace:** Foundation portion of `AT-SEL-01`; `DEV-01`; foundation safety-gate statement 2\
**Purpose:** Keep the real spatial-database check explicit and disposable while ordinary development remains offline and fast.

## What this proof covers

The profile proves one narrow infrastructure boundary:

1. A known `selection-valid-s1`-shaped WGS84 polygon can be saved to real PostgreSQL/PostGIS.
2. Its owner, organisation, inclusive dates, requested collection, SRID `4326`, longitude/latitude coordinates, and topology can be reloaded correctly.

It does **not** yet prove authenticated submission, GeoJSON input validation, request bounds, review UI, migrations, worker behaviour, or full `AT-SEL-01` acceptance behaviour.

## Deliberate runtime boundary

- [`compose.test.yml`](../../compose.test.yml) defines one disposable `postgis` service under the explicit `integration` profile.
- The service binds only to `127.0.0.1:54329`; it is not a public or server deployment profile.
- It uses the official `postgis/postgis:17-3.6` image. The locally verified image resolved to `sha256:1ac10b2551ba84ae05db8e7da477afcd0a3fede99bcb7705da2ee157390cb095` on the first proof run.
- The image currently needs `linux/amd64`. `compose.test.yml` declares that platform so Apple Silicon/Colima can use local emulation. The run proves correctness only; it is not performance evidence.
- The database name and host are checked by the test before connecting. It refuses any database other than `darkvessels_test` and any host other than `127.0.0.1` or `localhost`.
- The test profile contains only disposable local test credentials. They are not application, live-provider, server, or user credentials and must never be reused outside this isolated profile.

The current proof uses `EnsureCreatedAsync` because the persistence model has one table. Once the application schema stabilises, a migration-based test setup will replace it; no claim is made that migrations exist today.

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

`DarkVessels.Infrastructure` contains the EF Core/PostGIS persistence entity and mapping. `DarkVessels.Domain` does not reference EF Core, Npgsql, or NetTopologySuite. This preserves a small seam: later domain GeoJSON/AOI validation can remain independently testable while infrastructure owns spatial storage.

## Evidence and limitations

The tested round trip, intentional red states, ordinary-suite skip, image architecture issue, and teardown are recorded in [`LOG-2026-11-02-09`](../thesis/logbook.md#log-2026-11-02-09--real-postgis-aoi-persistence-proven-with-an-explicit-local-profile). This document is a local test-runbook only. CI/CD workflow YAML, deployment Compose/Dockerfiles, reverse proxy/TLS, secrets provisioning, and Hetzner work are deliberately deferred for an owner-present later phase.
