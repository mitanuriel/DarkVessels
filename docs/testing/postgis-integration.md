# DarkVessels — Local PostGIS Integration Profile

**Status:** Local spatial persistence/topology/geographic-area, opaque no-data and successful fixture-result processing, persisted-resource-access, protected selection/result read and preview access, authenticated creation/no-write, current `text[]`/source-mode round-trip, review-map HTTP, and protected fixture-checkout/order-read proofs completed; now used by the owner-approved CI verification workflow as a disposable test profile, not a deployment or Hetzner configuration\
**Trace:** Foundation portions of `AT-SEL-01`, `AT-SEL-02`, `AT-SEL-03`, `AT-LIFE-01`, `AT-AUTH-03`, `AT-AUTH-04`, `AT-RES-01`, and the safe-preview portion of `AT-RES-02`; a partial checkout/order proof of `AT-CHK-01..03` and `AT-OFFER-03`; support for the future `AT-LIVE-03` outcome classification; `DEV-01`, `FND-02`, `DEV-02`, `DEV-03`, `DEV-05`, and the no-data/success-persistence/result-review portions of `DEV-06`; foundation safety-gate statements 2–4\
**Purpose:** Keep the real spatial-database check explicit and disposable while ordinary development remains offline and fast.

## What this proof covers

The profile proves one narrow infrastructure boundary:

1. A known fixture WGS84 polygon can be saved to real PostgreSQL/PostGIS.
2. A fresh-database run reloads owner, organisation, inclusive dates, required `text[]` collections, canonical `fixture` source mode, SRID `4326`, longitude/latitude coordinates, and topology. It derives the expected leading coordinate from the versioned fixture rather than hard-coding a value from a different fixture.
3. A typed, structurally valid WGS84 exterior ring can be validated by a parameterized, read-only PostGIS query. `ST_IsValid(geometry, 0)` rejects the bowtie fixture, and `ST_Area(geometry::geography)` enforces the configured 25 km² limit without using planar NetTopologySuite area.
4. Two queued fixture terminal paths are proven: a trusted opaque `outcome-no-data` ID persists `NoData` with timestamps and a safe code; and a successful descriptor persists exactly one result after `Acquiring -> Processing -> Succeeded`. The success test intentionally uses an offer snapshot whose Sentinel-2 identifier/time differs from the shared Sentinel-1 outcome descriptor, proving persisted provenance originates in the selected offer rather than generic outcome JSON. Both paths are ignored by a second sequential processor call.
5. Three seeded selections prove buyer-own visibility, analyst same-organisation visibility, cross-organisation non-disclosure, and no platform-operator access to customer selections.
6. In an explicit `WebApplicationFactory`/PostGIS test, a fixture cookie becomes a trusted `RequestingUser`, reaches the server-side selection filter, and reads a protected selection-review route. Buyer-own and same-organisation analyst reads return `200`; same-organisation unowned, cross-organisation, and unknown identifiers return the same bare `404` without seeded selection metadata. The separate ordinary web test proves the operator is role-denied before this handler runs.
7. The same fresh profile proves the authenticated valid-selection POST persists trusted ownership, canonical source mode, collections, dates, and an SRID-4326 AOI before redirecting to review. Self-intersecting and over-area input produces safe field errors without adding a selection; the persisted review route emits the authorised map HTML contract.
8. A semantically matching persisted fixture selection can be re-authorised and rediscovered inside the checkout service before one order plus one required queued investigation is written in a transaction. A sequential replay of the same confirmation returns that one order; no-offer, unknown-offer, and invisible-selection attempts persist neither record. A same-organisation analyst may buy a visible buyer selection, and the resulting order owner is the analyst rather than the selection owner.
9. A controlled two-caller checkout test blocks both requests at fixture discovery after their initial replay lookup, then releases them to race on the unique confirmation key. Both callers receive the same order ID and exactly one queued investigation persists; from that controlled precondition and the database uniqueness rule, recovery through the unique-violation path is inferred.
10. An authenticated HTTP test-host flow re-reads the visible persisted selection and exact fixture offer, returns a simulated checkout form containing only a data-protected confirmation envelope, then confirms through the actual durable service. A valid checkout GET has zero durable side effect; a repeated POST returns the same order, while no-offer and unowned GET paths return a safe `404` and leave the order/investigation count at zero.
11. The persisted purchase-order read service returns a buyer's own order and a same-organisation analyst's order, while denying another buyer in the same organisation, another organisation, and the platform operator. The protected order route renders safe queued/fixture/quote status for the authorised buyer without customer ownership fields.
12. A succeeded result is materialised only with the authorised order query. The protected result and separately reauthorised preview routes return `200` to the owner and same-organisation analyst, while an unowned same-organisation buyer, cross-organisation buyer, and unknown order receive the same safe `404` from both routes. The page renders selected AOI/date context, source provenance, status, elapsed time, and a fixture preview endpoint, but not the stored opaque preview reference, result ID, marker-set identifier, customer owner, or organisation.

It does **not** prove a real-browser or external-authentication flow, browser JavaScript execution or accessibility, all date/collection/result-size bounds, a browser-executed checkout/order UI, a user cancellation journey, normalised failed-outcome execution, result-map marker rendering, migrations, a hosted Worker Service, concurrent/atomic work claiming, live-provider behaviour, or full acceptance behaviour. The ordinary Web tests separately cover envelope tamper/requester/route mismatch rejection and the recording-service no-call boundary. Only the topology/geographic-area portion of request bounds has a completed real-database proof here.

## Deliberate runtime boundary

- [`compose.test.yml`](../../compose.test.yml) defines one disposable `postgis` service under the explicit `integration` profile.
- The service binds only to `127.0.0.1:54329`; it is not a public or server deployment profile.
- Its health check probes PostgreSQL over TCP at `127.0.0.1:5432`, so `docker compose ... up --wait` does not report ready during the image's earlier Unix-socket-only bootstrap phase.
- It uses the official `postgis/postgis:17-3.6` image. The locally verified image resolved to `sha256:1ac10b2551ba84ae05db8e7da477afcd0a3fede99bcb7705da2ee157390cb095` on the first proof run.
- The image currently needs `linux/amd64`. `compose.test.yml` declares that platform so Apple Silicon/Colima can use local emulation. The run proves correctness only; it is not performance evidence.
- The database name and host are checked by the test before connecting. It refuses any database other than `darkvessels_test` and any host other than `127.0.0.1` or `localhost`.
- The test profile contains only disposable local test credentials. They are not application, live-provider, server, or user credentials and must never be reused outside this isolated profile.

The current proof uses `EnsureCreatedAsync` for the early persistence model. It cannot evolve an existing schema into the current selection/order/investigation mapping, so checkout integration tests intentionally recreate only the dedicated disposable database before their scenarios. Once the application schema stabilises, a migration-based test setup will replace it; no claim is made that migrations exist today.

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

The Infrastructure and Web PostGIS suites reset the same dedicated database. Where orders exist, cleanup removes investigations, then orders, then selections. Run the suites as separate explicit commands, not concurrently. No cross-assembly serialisation claim is made.

## Implementation boundary

`DarkVessels.Infrastructure` contains the EF Core/PostGIS persistence entities, mapping, deliberately small fixture processor, embedded typed fixture-outcome catalogue, shared server-side selection-visibility predicate, `PostGisAoiValidator`, `DataSelectionCreationService`, fixture checkout confirmation service, and purchase-order read service. The current processor resolves trusted versioned fixture outcomes for `NoData` and `Succeeded`; the latter persists one result with descriptor metadata but takes source mode, source identifier, and acquisition time only from the linked purchase order's immutable selected-offer snapshot. The authorised order query materialises that result only after its owner/same-organisation predicate. It is sequential and does not yet claim work atomically. `DarkVessels.Domain` does not reference EF Core, Npgsql, or NetTopologySuite. The checkout service has no Web dependency: it receives a trusted requester plus confirmation identity, rechecks selection visibility and an embedded fixture offer, then creates the aggregate. The Web result page resolves the fixed safe fixture SVG from an embedded resource through an opaque-reference map after its own visibility check; it does not expose a source filesystem path or static URL derived from the stored reference. The creation/checkout/result proofs are still local service or HTTP test-host results, not browser or deployment results.

## Evidence and limitations

The tested spatial round trip, topology/geographic-area validator, fixture-processor outcomes, persisted-resource filters, protected web selection read, intentional red states, ordinary-suite skips, image architecture issue, teardown, selection-creation boundary, requested-collection model check, source-mode model check, review-map contract, fresh database evidence, checkout proof, opaque no-data outcome proof, and selected-offer success-provenance proof are recorded in [`LOG-2026-11-02-09`](../thesis/logbook.md#log-2026-11-02-09--real-postgis-aoi-persistence-proven-with-an-explicit-local-profile), [`LOG-2026-11-03-01`](../thesis/logbook.md#log-2026-11-03-01--fixture-processor-persists-a-deterministic-no_data-outcome), [`LOG-2026-11-03-02`](../thesis/logbook.md#log-2026-11-03-02--persisted-access-proof-completes-the-net-foundation-safety-gate), [`LOG-2026-11-03-05`](../thesis/logbook.md#log-2026-11-03-05--protected-selection-read-proven-through-web-and-postgis), [`LOG-2026-11-03-08`](../thesis/logbook.md#log-2026-11-03-08--postgis-topology-and-geographic-area-validation-proven), [`LOG-2026-11-04-01`](../thesis/logbook.md#log-2026-11-04-01--requested-collection-set-policy-and-mapping-prepared), [`LOG-2026-11-04-06`](../thesis/logbook.md#log-2026-11-04-06--authenticated-selection-creation-boundary-implemented-and-http-tested), [`LOG-2026-11-04-07`](../thesis/logbook.md#log-2026-11-04-07--fixture-only-source-policy-snapshot-bounded-and-model-mapped), [`LOG-2026-11-05-01`](../thesis/logbook.md#log-2026-11-05-01--authorised-read-only-selection-review-map-contract-implemented), [`LOG-2026-11-09-01`](../thesis/logbook.md#log-2026-11-09-01--fresh-postgis-selection-creation-and-review-route-evidence-completed), [`LOG-2026-11-10-06`](../thesis/logbook.md#log-2026-11-10-06--durable-fixture-checkout-confirmation-proven-in-local-postgis), [`LOG-2026-11-10-07`](../thesis/logbook.md#log-2026-11-10-07--protected-simulated-checkout-and-order-status-proven), [`LOG-2026-11-10-08`](../thesis/logbook.md#log-2026-11-10-08--concurrent-checkout-recovery-and-no-side-effect-get-proven), [`LOG-2026-11-10-09`](../thesis/logbook.md#log-2026-11-10-09--opaque-fixture-no-data-fulfilment-proven), [`LOG-2026-11-11-07`](../thesis/logbook.md#log-2026-11-11-07--owner-approved-early-ci-verification-gate-configured), and [`LOG-2026-11-11-12`](../thesis/logbook.md#log-2026-11-11-12--fixture-success-result-preserves-selected-offer-provenance). This remains a local/test-profile runbook: its use by `ci.yml` creates no deployment topology. Deployment Compose/Dockerfiles, reverse proxy/TLS, live/server secret provisioning, and Hetzner work remain later owner-approved work.

The protected successful-result review and preview evidence is recorded in [`LOG-2026-11-11-13`](../thesis/logbook.md#log-2026-11-11-13--protected-fixture-result-review-and-preview-proven).
