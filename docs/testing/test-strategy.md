# DarkVessels — Test Strategy and Source Policy

**Status:** Approved at Gate A on 2 November 2026; selected foundation tests are now implemented\
**Tasks:** `TDD-04`\
**Purpose:** Define how the acceptance catalogue becomes a small, reliable .NET test suite without making ordinary development or CI dependent on Copernicus.

**Related documents:** [acceptance-test catalogue](../../specs/verification/acceptance-catalogue.md) · [fixture contract](../../specs/verification/fixture-contract.md) · [technical plan](../../specs/platform/plan.md)

## Non-negotiable test rules

1. Default tests are offline and fixture-driven. Missing live configuration fails closed rather than falling back to a network request.
2. Each implementation behaviour begins with the relevant failing automated test linked to an `AT-*` scenario.
3. Real PostgreSQL/PostGIS behaviour is tested in a separate explicit integration profile; SQLite or EF Core's in-memory provider must not stand in for spatial persistence.
4. Browser tests cover only a few critical fixture-mode journeys. Map assertions use stable coordinates/labels or DOM data, not fragile pixel comparisons.
5. Live Copernicus checks are opt-in, bounded, credentialed only on the server/test host, and never part of normal `dotnet test` or push CI.
6. Tests report facts. Fixture data may prove deterministic behaviour but never fabricate performance measurements.

## Intended test layers

| Layer | What it proves | Data / runtime | Default command? | Initial scope |
| --- | --- | --- | --- | --- |
| Acceptance catalogue | Required user-visible behaviour and negative paths. | Markdown `AT-*` scenarios. | N/A | Already specified. |
| Domain unit | Date, bounds, ownership rules, lifecycle, checkout idempotency. | In-memory objects; deterministic clock/IDs. | Yes | First executable tests. |
| Fixture component | Offer/outcome lookup and no-network guard. | `fixtures/v1`; fake provider. | Yes | Foundation gate. |
| PostGIS integration | GeoJSON mapping, persistence, resource authorisation, worker claim/state update. | Isolated PostgreSQL/PostGIS. | Separate profile | Foundation gate after domain tests. |
| Web integration | Razor Pages, Identity, server-side policies, safe responses. | Fixture provider plus test host. | Separate profile | After security/domain boundaries exist. |
| Client script unit | Safe read-only map bootstrap, narrow marker/AOI handling, and no-render fallback behaviour. | Node VM with deterministic DOM/Leaflet doubles and LCOV. | Yes | No browser or network dependency. |
| Browser | Map selection, mock checkout, result/marker presentation. | Fixture-mode local stack only. | Separate profile | Small P0 smoke suite. |
| Live integration | Actual bounded Copernicus adapter contract. | Explicit credentials and live policy. | Never default | Phase 4 only. |
| Deployment verification | Start/health/stop/restart on Hetzner. | Compose and redacted environment. | Manual/controlled CI | Phase 3. |

`DEV-09F-A` deliberately splits live-result evidence across two non-network layers. Fast offline domain/Infrastructure tests prove fixture/live nullability, source-matched terminal success, tracked-order/selection linkage, internal AOI/date/offer reconstruction, and typed terminal outcomes with a synthetic provider. One explicitly tagged PostGIS test then recreates only a dedicated disposable `darkvessels_test` database and round-trips the resulting live order, lifecycle events, provenance, opaque preview reference, fixed non-detection summary, and null fixture fields. It does not load credentials or contact CDSE. This layer is not Worker/Web composition, customer presentation, migration compatibility, or a substitute for the separately gated live checks.

`DEV-09F-B` separates schema-evolution evidence from the older recreate-only tests. The operational context has an immutable pre-live baseline and a second migration that drops `NOT NULL` only from the fixture outcome and marker-set columns. Offline tests fingerprint the baseline migration's own target model and exercise drift/history rejection; an explicitly tagged, separately isolated PostGIS suite creates the historical schema from frozen DDL independent of the migration/current model and proves empty migration, exact legacy adoption, fixture-row preservation, live-null persistence, idempotence, table-persistence/RLS drift rejection, safe fixture-only downgrade, and guarded unsafe-down refusal. The destructive profile requires the exact loopback database and port `54349`. The adopter is a code-level explicit boundary only: no CLI command, Web/Worker startup registration, or automatic migration invokes it. `dotnet ef database update` is appropriate for an empty or already migration-managed database, but must not be pointed at an old `EnsureCreated` database until a planned-downtime runner first invokes the guarded adopter. This is local compatibility evidence, not proof that the current demo or a production database was upgraded.

`DEV-09F-D` uses two safe presentation layers without provider composition. An ordinary Web test host supplies a synthetic completed live aggregate through the already substituted purchase-order read boundary and proves the distinct no-detection presentation, opaque-value absence, no fixture map, and safe preview `404`. One explicitly tagged Web/PostGIS scenario seeds the same valid live shape in a fresh separately named disposable database and confirms Buyer-own/Same-organisation Analyst access versus unowned Buyer denial. It does not configure `IProviderPreviewStore`, read a filesystem preview, construct `CopernicusDataProvider`, or contact CDSE; live image delivery remains separate from presentation until retention/compensation policy exists.

## Project and execution sequence

The solution remains intentionally empty until Gate A. After approval, create only this first small scaffold:

```text
src/DarkVessels.Domain/
tests/DarkVessels.Domain.Tests/
```

Use .NET 10 and xUnit for the first fast offline test layer. Do not create placeholder test classes, a web project, browser tests, database projects, or a provider implementation until the first small test-driven slice needs them.

The intended expansion sequence is:

1. `DarkVessels.Domain` and `DarkVessels.Domain.Tests` for validation/lifecycle rules.
2. A fixture-provider boundary and deterministic fixture component tests.
3. `DarkVessels.Infrastructure` plus an explicit PostGIS integration profile.
4. Razor Pages and Worker Service with web/worker integration tests.
5. A few fixture-mode browser checks.
6. The separate Copernicus live-check project/profile only after the fixture MVP is stable.

## First red-to-green sequence

| Order | First failing test intent | Catalogue trace | Why first |
| --- | --- | --- | --- |
| 1 | Reject a `DateRange` whose end precedes its start. | `AT-SEL-02` | Small pure rule; establishes the feedback loop. |
| 2 | Transition a queued investigation to acquiring and record a deterministic timestamp. | `AT-LIFE-01` | Establishes the core state model. |
| 3 | Reject a transition from a terminal investigation state. | `AT-LIFE-02` | Prevents misleading lifecycle recovery. |
| 4 | Repeated checkout confirmation creates one order and one queued investigation. | `AT-CHK-02` | Establishes the important idempotency boundary. |
| 5 | Same fixture selection returns known offers without network use. | `AT-OFFER-01`, `AT-FIX-01` | Proves fixture-first provider behaviour. |
| 6 | Persist and reload a known valid AOI with real PostGIS. | `AT-SEL-01` | Proves the first infrastructure-dependent boundary. |

## Source policy

| Mode | May run by default? | Provider | Required controls |
| --- | --- | --- | --- |
| `Fixture` | Yes | `FixtureDataProvider` | No network; no credentials; deterministic manifest version. |
| `LiveDisabled` | Yes, for guard tests | No live provider is constructed. | Any live request fails safely before provider contact. |
| `Live` | No | `CopernicusDataProvider` | Server-side configuration and explicit test gate. |

A live test must require all of the following:

1. `SourcePolicy:Mode=Live` and `SourcePolicy:LiveEnabled=true`.
2. `RUN_LIVE_COPERNICUS_TESTS=true` in the test environment.
3. Required server-side credentials present through untracked/local or CI secret configuration.
4. A named bounded fixture request and approved collection scope.
5. A controlled/manual CI trigger, never a normal push workflow.

If any condition is absent, the check is skipped or fails with a clear configuration message before contacting the provider.

**Current `DEV-09D` implementation:** `CopernicusLiveCatalogTests` is marked `Category=LiveCopernicus` and its custom fact skips unless `RUN_LIVE_COPERNICUS_TESTS=true`. After that explicit gate, the test loads only the Worker User Secrets store and environment configuration, then separately requires canonical live mode, explicit enablement, and both credential values before constructing the guarded adapter. Its named request is limited to one Sentinel-1 offer for the fixed 9 September through the fractional-second-inclusive end of 9 October 2024 and a small WGS84 polygon. The live `HttpClient` disables automatic redirects. The ordinary offline adapter suite uses a recording HTTP handler and no public network; its hardened cases cover the 512-position cap, token/source-ID character rules, token-endpoint `400`, cached-token `401` invalidation, exact response identity/AOI overlap, and 4-/6-value bounding boxes. The implementation separately guards the serialised request at 64 KiB; that guard is not directly reachable after the stricter AOI-position limit. At the current local verification, `36` offline provider cases passed. The separately authorised live category then passed `1` test with `0` failures: CDSE accepted OAuth and returned exactly one sanitised Sentinel-1 offer in `823 ms`; the complete command took `1.3023 s`. No credential, token, source identifier, or raw payload was printed. Default CI remains unchanged and receives no live credentials. The exact masked setup, run, result, and cleanup procedure is documented in the [controlled Copernicus live catalogue check](copernicus-live.md).

## PostGIS and browser runtime policy

- The default fast test command must not require Docker.
- PostGIS integration tests will use an explicit Docker Compose test profile with a real `postgis/postgis` service. The integration command starts the profile, runs only tagged integration tests, and tears it down in a documented way.
- The current [local PostGIS profile](postgis-integration.md) is an isolated test harness only. It is not deployment YAML and does not authorise CI/CD, server, or Hetzner work.
- Browser tests run only against a local fixture-mode stack and assert stable map data/labels. They do not reach a live provider.
- The locked Node client-script test runs in the normal CI path for the implemented read-only map guards. It exercises JavaScript against deterministic doubles and is not browser, keyboard, visual, tile-service, or accessibility evidence.
- The small browser suite is deferred to Phase 3/`DEV-10`, once the meaningful fixture journey spans sign-in, selection, offers, simulated checkout, and result presentation. It does not block an otherwise-complete Phase 2 functional slice.
- This keeps local feedback fast while still providing genuine spatial/database and end-to-end evidence when deliberately requested.

## Early continuous-integration policy

The owner approved a narrow verification workflow on 11 November 2026 while Phase 2 remains in progress. It is a feedback mechanism for the already-implemented TDD layers, not evidence that the P0 fixture journey, Phase 3, deployment, or live integration is complete.

The required CI path restores the locked Node client-test tooling and the SDK pinned in `global.json`, runs the deterministic client-map unit contract, verifies formatting, builds Release with warnings as errors, runs every default test project with coverage, starts the existing disposable PostGIS profile, and then runs the tagged Infrastructure and Web categories sequentially. It publishes test/coverage artifacts. It must never enable live mode or accept live credentials.

Browser tests join the required path only when the small fixture journey exists and is stable. Live checks, deployment, image publication, and Hetzner verification remain separate controlled work. Optional SonarQube Cloud analysis collects coverage from the default offline suites, the explicitly started tagged PostGIS suites, and the deterministic Node client-map LCOV report, so its quality gate sees the implemented fixture, spatial-persistence, and client-guard layers rather than treating them as untested. It only begins after its exact project configuration and token are provided as repository settings; the core CI gate does not become optional when SonarQube is unconfigured. See [the CI verification profile](ci-pipeline.md).

TDD remains the first feedback loop: developers make the smallest relevant test fail, implement to green, and run the affected tests locally. CI and SonarQube Cloud are the second, independent feedback loop after commits are pushed. They re-run the shared regression/quality contract and must not be used to justify skipping a local red-green-refactor cycle, a PostGIS proof where one is relevant, or the factual evidence required by the [delivery routine](../requirements/delivery-routine.md).

## Measurement and evidence policy

For every completed investigation, record actual values when available for:

- source mode, AOI area, date range, collection, and effective bounds;
- catalogue duration, acquisition/preview duration, processing duration, and total duration;
- product count and preview/produced byte count; and
- outcome/error category, retry count where implemented, and correlation identifier.

Fixture tests assert that measurement fields exist or are explicitly `unavailable`; they never invent timings. Live or deployed performance evidence uses a named bounded request, records its environment, and states limitations such as provider variability.

## Gate A review points

1. Confirm the test-layer sequence and Compose-based PostGIS integration approach.
2. Confirm fixture-first/offline-by-default and the explicit live-test gate.
3. Confirm the provisional request bounds in the fixture contract.
4. Confirm that xUnit is the initial .NET test framework.

## QA-MUT-01

**Diagnostic specification.** Can the existing xUnit Domain suite detect changes to date ordering and inclusive limits? Trace [FR-02, US-01 AC2, US-02 AC1, US-11 AC1, QR-03 and QR-07](../../specs/platform/specs.md) to the date checks in [AT-SEL-02 and AT-SEL-03](../../specs/verification/acceptance-catalogue.md). This experiment cannot establish absence of downstream side effects or completeness of the requirements.

1. Opt in locally in an isolated worktree. Require a passing Release Domain.Tests baseline. Use pinned Stryker.NET 5.0.0, VSTest, one worker and at most 600 seconds per mutation run. Keep Stryker out of default restores, CI and deployment. The [Sonar workflow](ci-pipeline.md#sonarqube-cloud-analysis) covers the Python runner using simulated processes. No providers, credentials, Docker, dashboard or score gate.
2. Require readable local HTML and JSON reports for that run. Verify the only source with reported mutants is `src/DarkVessels.Domain/Selections/DateRange.cs` and at least one mutant is killed, survives or has no coverage. If setup, baseline, time limit or report validation fails, record the blocker without a score.
3. Record revision, SDK, tool, command, elapsed time, every status count, limitations and survivor analysis. For a requirement gap, add a focused assertion first, verify against unchanged code and repeat under the same cap to check detection. Leave equivalent or unspecified changes documented. Keep generated output outside Git.

[Technical plan](../../specs/platform/plan.md#qa-mut-01) · [Task](../../specs/platform/tasks.md#qa-mut-01)

### Reproduce the pilot

From a clean, isolated POSIX worktree with Python 3.9+, the SDK in `global.json`, adequate free space and access to official NuGet for audit data and missing packages, run from the root:

```sh
df -h .
python3 scripts/date-range-mutation.py
```

The [runner](../../scripts/date-range-mutation.py) installs the pinned CLI on first use in `~/.cache/DarkVessels/date-range/5.0.0/tools`, outside synced Documents. It restores only Domain.Tests and its reference, runs the Release baseline and starts the 600-second clock at Stryker launch. Use the printed paths under `artifacts/date-range/run-*/reports/`. Open the HTML locally and check the JSON file entries with nonempty `mutants`. Reports contain source and local paths. Keep them private and out of Git.

Stryker 5 enumerates candidates across Domain before applying `--mutate Selections/DateRange.cs`. The filter limits mutation tests and reported mutants, **not initial candidate generation**. The runner checks the project root, sole nonempty file path and source text. Discard partial results on nonzero exit. Review survivors against requirements before adding tests. [Observed runs and limitations](../thesis/logbook.md#qa-mut-01)
