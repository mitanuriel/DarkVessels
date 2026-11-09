# DarkVessels — Local PostGIS Integration Profile

**Status:** Local spatial persistence/topology/geographic-area, fixture-processor, persisted-resource-access, protected selection-read, authenticated creation/no-write, current `text[]`/source-mode round-trip, and persisted review-map HTTP proofs completed; not a deployment, CI/CD, or Hetzner configuration\
**Trace:** Foundation portions of `AT-SEL-01`, `AT-SEL-02`, `AT-SEL-03`, `AT-LIFE-01`, `AT-AUTH-03`, and `AT-AUTH-04`; support for the future `AT-LIVE-03` outcome classification; `DEV-01`, `FND-02`, `DEV-02`, `DEV-03`; foundation safety-gate statements 2–4\
**Purpose:** Keep the real spatial-database check explicit and disposable while ordinary development remains offline and fast.

## What this proof covers

The profile proves one narrow infrastructure boundary:

1. A known fixture WGS84 polygon can be saved to real PostgreSQL/PostGIS.
2. A fresh-database run reloads owner, organisation, inclusive dates, required `text[]` collections, canonical `fixture` source mode, SRID `4326`, longitude/latitude coordinates, and topology. It derives the expected leading coordinate from the versioned fixture rather than hard-coding a value from a different fixture.
3. A typed, structurally valid WGS84 exterior ring can be validated by a parameterized, read-only PostGIS query. `ST_IsValid(geometry, 0)` rejects the bowtie fixture, and `ST_Area(geometry::geography)` enforces the configured 25 km² limit without using planar NetTopologySuite area.
4. One queued deterministic `fixture` / `no_data` investigation can be processed, persisted as `NoData` with timestamps and a safe code, then ignored by a second sequential processor call.
5. Three seeded selections prove buyer-own visibility, analyst same-organisation visibility, cross-organisation non-disclosure, and no platform-operator access to customer selections.
6. In an explicit `WebApplicationFactory`/PostGIS test, a fixture cookie becomes a trusted `RequestingUser`, reaches the server-side selection filter, and reads a protected selection-review route. Buyer-own and same-organisation analyst reads return `200`; same-organisation unowned, cross-organisation, and unknown identifiers return the same bare `404` without seeded selection metadata. The separate ordinary web test proves the operator is role-denied before this handler runs.
7. The same fresh profile proves the authenticated valid-selection POST persists trusted ownership, canonical source mode, collections, dates, and an SRID-4326 AOI before redirecting to review. Self-intersecting and over-area input produces safe field errors without adding a selection; the persisted review route emits the authorised map HTML contract.

It does **not** prove a real-browser or external-authentication flow, browser JavaScript execution or accessibility, all date/collection/result-size bounds, a browser-executed map, offers/orders/results, migrations, a hosted Worker Service, concurrent/atomic work claiming, live-provider behaviour, or full acceptance behaviour. Ordinary Web tests separately cover the recording-service submission/no-call boundary and a read-only review-map contract. Only the topology/geographic-area portion of request bounds has a completed real-database proof here.

## Deliberate runtime boundary

- [`compose.test.yml`](../../compose.test.yml) defines one disposable `postgis` service under the explicit `integration` profile.
- The service binds only to `127.0.0.1:54329`; it is not a public or server deployment profile.
- It uses the official `postgis/postgis:17-3.6` image. The locally verified image resolved to `sha256:1ac10b2551ba84ae05db8e7da477afcd0a3fede99bcb7705da2ee157390cb095` on the first proof run.
- The image currently needs `linux/amd64`. `compose.test.yml` declares that platform so Apple Silicon/Colima can use local emulation. The run proves correctness only; it is not performance evidence.
- The database name and host are checked by the test before connecting. It refuses any database other than `darkvessels_test` and any host other than `127.0.0.1` or `localhost`.
- The test profile contains only disposable local test credentials. They are not application, live-provider, server, or user credentials and must never be reused outside this isolated profile.

The current proof uses `EnsureCreatedAsync` for the early persistence model. It cannot evolve an existing scalar requested-collection schema into the current `text[]` mapping, so a collection-set integration run must start from a freshly recreated disposable database. Once the application schema stabilises, a migration-based test setup will replace it; no claim is made that migrations exist today.

## Commands

The ordinary project-level suites need neither Docker nor a database connection. The Infrastructure and Web suites run their PostGIS tests as skipped:

```sh
dotnet test tests/DarkVessels.Domain.Tests/DarkVessels.Domain.Tests.csproj --no-restore
dotnet test tests/DarkVessels.Infrastructure.IntegrationTests/DarkVessels.Infrastructure.IntegrationTests.csproj --no-restore
dotnet test tests/DarkVessels.Web.IntegrationTests/DarkVessels.Web.IntegrationTests.csproj --no-restore
```

Run the real spatial check only when intentionally requested:

```sh
docker compose -f compose.test.yml --profile integration up -d --wait
export DARKVESSELS_POSTGIS_CONNECTION='<dedicated loopback connection matching compose.test.yml>'
dotnet test tests/DarkVessels.Infrastructure.IntegrationTests/DarkVessels.Infrastructure.IntegrationTests.csproj --no-restore --filter 'Category=PostGIS'
dotnet test tests/DarkVessels.Web.IntegrationTests/DarkVessels.Web.IntegrationTests.csproj --no-restore --filter 'Category=PostGIS'
docker compose -f compose.test.yml --profile integration down
```

The connection string is local-only and must use the disposable profile's database, user, and password. It is intentionally supplied through the environment rather than being embedded in test source.

The Infrastructure and Web PostGIS suites reset the same dedicated `data_selections` table. Run them as separate explicit commands, not concurrently. No cross-assembly serialisation claim is made.

## Implementation boundary

`DarkVessels.Infrastructure` contains the EF Core/PostGIS persistence entities, mapping, deliberately small fixture processor, server-side selection-read filter, `PostGisAoiValidator`, and `DataSelectionCreationService`. `DarkVessels.Domain` does not reference EF Core, Npgsql, or NetTopologySuite. The creation service receives typed domain input plus trusted identity, validates topology/area before writing an SRID-4326 polygon, and derives ownership server-side. Its fresh local Web/PostGIS scenarios now prove the valid write/redirect and safe no-write paths; that is still an HTTP test-host result, not a browser or deployment result.

## Evidence and limitations

The tested spatial round trip, topology/geographic-area validator, fixture-processor outcome, persisted-resource filters, protected web selection read, intentional red states, ordinary-suite skips, image architecture issue, teardown, selection-creation boundary, requested-collection model check, source-mode model check, review-map contract, and fresh database evidence are recorded in [`LOG-2026-11-02-09`](../thesis/logbook.md#log-2026-11-02-09--real-postgis-aoi-persistence-proven-with-an-explicit-local-profile), [`LOG-2026-11-03-01`](../thesis/logbook.md#log-2026-11-03-01--fixture-processor-persists-a-deterministic-no_data-outcome), [`LOG-2026-11-03-02`](../thesis/logbook.md#log-2026-11-03-02--persisted-access-proof-completes-the-net-foundation-safety-gate), [`LOG-2026-11-03-05`](../thesis/logbook.md#log-2026-11-03-05--protected-selection-read-proven-through-web-and-postgis), [`LOG-2026-11-03-08`](../thesis/logbook.md#log-2026-11-03-08--postgis-topology-and-geographic-area-validation-proven), [`LOG-2026-11-04-01`](../thesis/logbook.md#log-2026-11-04-01--requested-collection-set-policy-and-mapping-prepared), [`LOG-2026-11-04-06`](../thesis/logbook.md#log-2026-11-04-06--authenticated-selection-creation-boundary-implemented-and-http-tested), [`LOG-2026-11-04-07`](../thesis/logbook.md#log-2026-11-04-07--fixture-only-source-policy-snapshot-bounded-and-model-mapped), [`LOG-2026-11-05-01`](../thesis/logbook.md#log-2026-11-05-01--authorised-read-only-selection-review-map-contract-implemented), and [`LOG-2026-11-09-01`](../thesis/logbook.md#log-2026-11-09-01--fresh-postgis-selection-creation-and-review-route-evidence-completed). This document is a local test-runbook only. CI/CD workflow YAML, deployment Compose/Dockerfiles, reverse proxy/TLS, secrets provisioning, and Hetzner work are deliberately deferred for an owner-present later phase.
