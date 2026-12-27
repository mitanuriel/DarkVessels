# DarkVessels — Progressive .NET Technical Plan

**Status:** Approved direction v1.0 — lean .NET selected; Gate A is approved and the .NET foundation safety gate passed on 3 November 2026\
**Planning context:** Solo project, approximately two months, with C#/.NET as a deliberate learning goal\
**Purpose:** Build a small, testable, presentation-safe DarkVessels platform as a controlled case study for the final thesis/report. The platform is the means to produce credible evidence about software quality, DevOps, infrastructure, CI/CD, deployment, and operational trade-offs.

**Related documents:** [validated product specification](specs.md) · [task backlog](tasks.md) · [thesis evidence logbook](../../docs/thesis/logbook.md) · [thesis evidence index](../../docs/thesis/evidence-index.md)

## Implementation status · 27 December 2026

The phases below preserve the original sequence. Changes [002](../changes/002-live-preview-checkout/tasks.md) and [005](../changes/005-sentinel-2-preview/tasks.md) connected live checkout for radar and opt-in optical previews. [Change 007](../changes/007-deployment/tasks.md) records automatic private fixture deployments. See the [evidence review](../../docs/thesis/logbook.md#verification-record-review) for environment boundaries and open checks.

## 1. Decision record

### Decision

DarkVessels will initially use a **lean .NET modular monolith**.

### Rationale

It supports the validated product flow while giving meaningful C#/.NET experience. The solution deliberately keeps only the parts needed for the school project: server-rendered pages, map selection, a durable order lifecycle, one background worker, deterministic fixtures, controlled live Copernicus access, tests, containers, and Hetzner deployment. Each decision and outcome will be logged as report evidence rather than reconstructed from memory at the end.

### Consequence

The project is **not** a recreation of the startup's Python/CV platform. It will not introduce a SPA, Blazor, microservices, Redis/RabbitMQ, CV/AIS/SNAP processing, native bulk downloads, Kubernetes, real payment, or a large monitoring platform.

### Contingency

Django remains an **early-pivot fallback only**, not a parallel implementation. If the narrowly defined .NET foundation fails its time-boxed safety gate in Phase 1, we decide early and reuse the technology-neutral specification, acceptance scenarios, and fixtures. We do not plan a late rewrite.

## 2. The deliberately simple target platform

```text
Browser
  -> ASP.NET Core Razor Pages
       + small JavaScript/Leaflet map component
       + ASP.NET Core Identity and role/resource checks
       + application rules and provider boundary
  -> PostgreSQL + PostGIS

Separate .NET Worker Service
  -> claims a durable investigation/job from PostgreSQL
  -> Fixture provider by default
  -> Live Copernicus provider only when explicitly enabled
  -> stores a small rendered preview in a mounted volume

Docker Compose: web + worker + PostGIS
Optional for public deployment: reverse proxy/TLS
```

| Concern | Chosen direction | Keep it simple by |
| --- | --- | --- |
| Web application | ASP.NET Core Razor Pages. | Use server-rendered pages for sign-in, orders, checkout, and status instead of a separate frontend application. |
| Interactive map | Leaflet plus a small drawing/map script. | Limit JavaScript to AOI drawing, image overlay, and clearly labelled demo markers. |
| Identity | ASP.NET Core Identity with seeded demonstrator accounts plus explicitly enabled fixture-demo registration. | A new demo account receives only Buyer and a server-generated private organisation identifier; no production/open registration, recovery, SSO, invitation, or role administration in P0. |
| Ownership | Role policies plus resource-level checks. | Test buyer-own and analyst-organisation access on server-side records; do not rely on hiding UI controls. |
| Spatial data | EF Core, Npgsql, PostgreSQL/PostGIS, and NetTopologySuite. | Store/validate a bounded AOI; do not build advanced GIS analysis. |
| Async work | One Worker Service and a durable PostgreSQL investigation/job record. | One worker and one job type; no external broker in P0. |
| Satellite provider | Fixture provider and controlled Copernicus provider behind one contract. | Make fixture mode the default; use real credentials only in opt-in runs. |
| Result storage | Metadata/provenance in PostgreSQL; small rendered previews in a mounted volume. | Never store large native satellite products in the database. |
| Deployment | Docker Compose, CI, and one Hetzner VM. | Add a reverse proxy/TLS only when the environment is publicly exposed. |

## 3. Scope guardrails

### Keep in the initial implementation

- One web application, one worker, and one PostgreSQL/PostGIS database.
- Razor Pages, a small Leaflet map integration, and server-side role/ownership checks.
- Fixture-mode end-to-end flow before any live API work.
- A human-readable clipped/rendered preview, not a full native satellite product.
- A durable lifecycle: `queued -> acquiring -> processing -> succeeded | no_data | failed`.
- Tests written first for each behaviour, plus a small number of real-database and browser checks.

### Do not add until the P0 platform is complete

- React/Next, Blazor, API/frontend separation, or a mobile application.
- Redis, RabbitMQ, Celery, Kubernetes, microservices, or a generic event platform.
- Vessel detection, AIS matching, ML/CV/SNAP, model training, or super-resolution.
- Native-product bulk download, object storage, multiple workers, autoscaling, or a full monitoring stack.
- Real payment, production/open registration, email verification, password recovery, lockout, organisation invitation/approval, procurement workflow, or external identity integration.

### Scope-cut order if time becomes tight

1. Limit the **live** implementation to Sentinel-1 first; retain the established fixture coverage.
2. Postpone P1 retry automation, formal performance view, retention automation, and recorded analyst review.
3. Reduce presentation polish, not test coverage of the core workflow or access control.

Live Copernicus remains a validated P0 requirement. Fixture mode protects the demonstration while live work is being completed; it does not silently remove the live requirement.

### Owner-present infrastructure boundary

Platform code, TDD, fixtures, and the narrow local PostGIS test profile may continue while the fixture-mode MVP is built. The project owner wants to be present for the later infrastructure work. Therefore, do **not** create or configure any CI/CD workflow YAML, deployment-specific Dockerfile/Compose file, reverse proxy/TLS configuration, secret provisioning, or Hetzner resource without an explicit owner-present session and confirmation.

**Owner-approved early CI exception (11 November 2026):** In an explicit owner-present session, the owner approved a narrow GitHub Actions verification workflow before Phase 2 is complete. It runs the existing formatter, warning-free Release build, fixture-default tests, and sequential disposable PostGIS categories; it has no live credentials, deployment, image publication, or Hetzner action. This starts neither Phase 3 nor deployment work: it makes the already-implemented TDD layers regressible while the remaining Phase 2 functionality is built. The full contract and exclusions are in [the CI verification profile](../../docs/testing/ci-pipeline.md).

[`compose.test.yml`](../../compose.test.yml) is an exception only in the narrow sense that it is a disposable loopback-only test harness for the current PostGIS integration test. It is not a web/worker deployment topology and must not be extended into one before the deferred infrastructure phase. See the [local PostGIS profile](../../docs/testing/postgis-integration.md).

## 4. Test-first development rules

TDD is the foundation of this plan.

**“Tests first” does not mean writing every future line of test code before a .NET project exists.** It means:

1. Before production code, write a technology-neutral acceptance-test catalogue from the validated acceptance criteria.
2. Before each small implementation behaviour, write the relevant failing automated test or tests.
3. Implement the smallest code that makes the test pass.
4. Refactor only while the full relevant test set remains green.
5. Keep live Copernicus tests explicitly separate from the default offline suite.

### Delivery routine for every slice

The project follows the mandatory [test-first delivery routine](../../docs/requirements/delivery-routine.md) for every task: confirm readiness; branch from current `develop`; make the smallest relevant test red; implement and refactor to green; verify locally; record factual evidence; commit and push; validate the feature PR through CI/SonarQube Cloud; merge to `develop`; and move only a verified release PR from `develop` to `main`. CI is the independent regression gate after local TDD work; it does not replace acceptance evidence or authorise deployment.

### Test layers

| Layer | Purpose | Default data source |
| --- | --- | --- |
| Acceptance scenarios | Prove the user-visible P0 behaviour and negative paths. | Written before coding; technology-neutral and traceable to `US-*`/`FR-*`/`QR-*`. |
| Domain unit tests | Prove lifecycle, validation, ownership, order, and idempotency rules quickly. | In-memory domain objects and deterministic clocks/identifiers/providers. |
| Integration tests | Prove data mapping, PostGIS AOI persistence, permissions, worker claim/state changes, and provider contracts. | Real isolated PostgreSQL/PostGIS plus fixture provider. |
| Browser tests | Prove a small number of critical user paths, including map selection, mock checkout, and result presentation. | Fixture mode only. |
| Live integration checks | Prove the external Copernicus adapter with configured credentials and safe request limits. | Explicit opt-in only; never a default CI dependency. |

### The initial test artefacts

Before feature implementation, create and validate:

- a traceability matrix: story → functional/quality requirement → acceptance scenario → implementation slice → evidence;
- a P0 acceptance-test catalogue, including denied access, invalid AOI/date, no-offer, `no_data`, failure, and simulated-marker paths;
- versioned fixtures: demo users/roles, organisations, GeoJSON AOIs, date ranges, offers, previews, markers, lifecycle outcomes, and safe error responses; and
- a test-environment design that uses actual PostgreSQL/PostGIS where spatial/database behaviour matters.

**Current Phase 0 artefacts:** [P0 traceability matrix](../../docs/testing/traceability.md), [P0 acceptance-test catalogue](../verification/acceptance-catalogue.md), [fixture contract v1](../verification/fixture-contract.md), and [test strategy](../../docs/testing/test-strategy.md). They remain the specification baseline. Selected foundation behaviour is now automated and evidenced in the logbook; the full P0 catalogue is not yet automated or passed.

**Current architecture direction:** [minimal domain/lifecycle design](../../docs/architecture/minimal-domain-and-lifecycle.md), [security/UI/operations design](../../docs/architecture/security-ui-operations.md), [map-first web experience](map-first-web-experience.md), and [Gate A review](../../docs/architecture/gate-a-review.md) were approved at Gate A or subsequently specified by the project owner. `UX-02` to `UX-04` now provide locally tested map-first shell, safe order-index, full-map selection composition, and client/markup contracts; the described browser, worker, security, operational, live-provider, and deployment behaviours otherwise remain implementation work rather than established runtime facts.

## 5. Progressive delivery plan

Each phase has a clear outcome. We do not start the next phase merely because time has passed.

Each phase exit also requires a factual entry in the [thesis evidence logbook](../../docs/thesis/logbook.md) and a link from the [evidence index](../../docs/thesis/evidence-index.md). A planned activity is not an observed result.

### Phase 0 — Test-first design (no production behaviour)

**Goal:** Make the required behaviour executable on paper before choosing how to implement it.

| Work | Evidence of completion |
| --- | --- |
| Build the traceability matrix. | Every P0 story and requirement has a route to tests, implementation work, and final evidence. |
| Turn P0 acceptance criteria into technology-neutral scenarios. | Happy path, denial, validation, no-offer, no-data, and failure scenarios have stable IDs. |
| Define fixtures and source policy. | Safe local AOI/offer/preview/marker data and demo accounts exist as a documented contract. |
| Define the minimum architecture boundaries. | Web, worker, database, provider, preview storage, map, and authorisation responsibilities are clear. |

**Exit criterion:** We can describe the first fixture-mode vertical slice as a sequence of failing tests without inventing new requirements.

### Phase 1 — .NET test foundation and safety gate

**Goal:** Prove that the selected stack is understandable and capable before building broad product functionality.

Start with a single test-first walking skeleton, not a large empty solution.

| Work | Test-first proof |
| --- | --- |
| Set up the .NET solution, one test framework, and a test command. | A small domain rule has a red → green → refactor history. |
| Set up isolated PostgreSQL/PostGIS integration testing. | A known GeoJSON AOI persists and reloads correctly in a real database test. |
| Establish the fixture provider contract. | The same fixture selection returns a known offer/result without network access. |
| Establish the Worker Service boundary. | A persisted fixture investigation is claimed and reaches one expected terminal state. |
| Establish demo authentication/authorisation. | Buyer/analyst access tests prove the required visibility boundary on a persisted record. |

**Time box:** At most one focused week.

#### Foundation safety gate

Continue with .NET only when all four statements are true:

1. A C# domain rule can be implemented confidently through a failing test.
2. A bounded AOI persists/reloads in PostgreSQL/PostGIS through an integration test.
3. A fixture job crosses the worker boundary and persists its final state.
4. Buyer/analyst access is enforced on persisted data.

If the gate fails, make the Django pivot decision **then**, while the reusable specification/scenarios/fixtures still preserve most planning work. Do not wait for a late rewrite.

**Foundation safety-gate result (3 November 2026): Passed — continue with .NET for the fixture-mode MVP.** The four narrow proofs are: (1) a `DateRange` TDD slice ([`LOG-2026-11-02-07`](../../docs/thesis/logbook.md#log-2026-11-02-07--gate-a-approved-and-first-daterange-tdd-slice-completed)); (2) real PostGIS AOI persistence ([`LOG-2026-11-02-09`](../../docs/thesis/logbook.md#log-2026-11-02-09--real-postgis-aoi-persistence-proven-with-an-explicit-local-profile)); (3) fixture processor/persistence `no_data` ([`LOG-2026-11-03-01`](../../docs/thesis/logbook.md#log-2026-11-03-01--fixture-processor-persists-a-deterministic-no_data-outcome)); and (4) persisted buyer/analyst resource filtering ([`LOG-2026-11-03-02`](../../docs/thesis/logbook.md#log-2026-11-03-02--persisted-access-proof-completes-the-net-foundation-safety-gate)). This is a feasibility and learning-risk decision only. It does **not** prove Identity/session authentication, a hosted worker, atomic concurrent claiming, the complete P0 workflow, migrations, live Copernicus, CI/CD, or Hetzner deployment.

### Phase 2 — Fixture-mode MVP vertical slices

**Goal:** Create the complete, presentation-safe product flow without relying on a live external service.

For every row, write/extend the acceptance and automated tests first, then implement the smallest behaviour needed to make them pass.

| Order | Vertical slice | Primary specification trace |
| --- | --- | --- |
| 1 | Sign-in, seeded accounts, buyer/analyst organisation visibility, and access denial. | US-00, FR-18, FR-23, QR-12, QR-14 |
| 1a | Fixture-demo Buyer registration with a private server-generated organisation identifier and automatic entry to the protected map. | US-16, FR-27, QR-01, QR-03, QR-12, QR-14 |
| 2 | Map shell, AOI/date/collection selection, and server-side bounds validation. | US-01, US-02, FR-01, FR-02, FR-19 |
| 3 | Deterministic fixture offers and no-offer path. | US-12, FR-22 |
| 4 | Simulated checkout, one logical order/investigation, and visible queued status. | US-11, US-05, FR-03, FR-09, FR-20 |
| 5 | Fixture worker fulfilment, persisted lifecycle, provenance, and result review. | US-03, US-05, US-07, FR-04, FR-05, FR-08 to FR-10 |
| 6 | Result-map preview overlay and clearly labelled simulated markers. | US-07, US-14, FR-21, FR-24, QR-11, QR-15 |
| 7 | Safe diagnostics, health/readiness, and lifecycle evidence. | US-09, FR-14 to FR-16, QR-10 |

**Current execution note (11 November 2026):** `DEV-08A` is the deliberately narrow first part of slice 7: create an opaque correlation identifier at checkout, persist only redacted lifecycle evidence, and let a Platform Operator retrieve that record at an unguessable detail route. It does not create a search/list endpoint, expose customer/order/selection/result data, accept raw provider payloads, or claim health readiness. `AT-OPS-02` needs a real diagnostic redaction seam; `AT-OPS-03` needs a real database probe and worker heartbeat before a readiness endpoint would be meaningful.

**`DEV-08B` update (11 November 2026):** `AT-OPS-02` now has a deliberately small controlled redaction seam. A transient test diagnostic may contain the inert sentinel and token-/configuration-like strings, but the implementation drops those fields and maps only a closed diagnostic kind to a trusted category, allow-listed code, and embedded safe text. Captured structured-log, real-PostGIS, and protected operator-page tests prove that those synthetic values do not reach the log entry, durable operator projection, serialised record, or rendered HTML. This is not a live-provider, real-secret, deployed-log, or browser claim. `AT-OPS-03` still requires a real database probe and worker heartbeat before a readiness endpoint would be meaningful.

**`DEV-08C` update (11 November 2026):** `AT-OPS-03` now has a separate .NET Worker executable, a one-row durable heartbeat written only after a successful fixture processor cycle, and safe Web health endpoints. `/health/live` proves only that the Web process can answer; `/health/ready` performs a bounded database reachability probe and requires the configured worker's heartbeat to be present, non-future, and recent. Its `database` and `worker` statuses are fixed safe strings, and a missing/stale worker or unavailable database produces `503` without serialising diagnostic detail. The local proofs cover a hosted-worker cycle seam, a real idle PostGIS cycle, and fresh/missing/stale/unreachable readiness paths. This does not provide a deployed Compose topology, migrations, multiple-worker atomic claims, a live-provider probe, browser/operator dashboard, or QR-10 measurement evidence.

**`DEV-08D` update (17 November 2026):** The terminal performance-evidence record now retains an observed queue age only when the persisted sequence-zero `Queued` event precedes the durable `Acquiring` claim. The existing live provider seam already records its monotonic acquisition duration when available; it now records explicit `0` automatic retries because the current worker has no retry scheduler. The protected comparison report keeps these values nullable and renders unavailable history/fixture timing as `Unavailable`, never as an estimate or zero. A fifth migration adds only nullable columns and refuses a downgrade that would discard recorded queue/retry values. This remains controlled/synthetic evidence and does not implement retry policy, queue scheduling, a live provider probe, deployed telemetry, or a benchmark.

**Architecture and contract review:** Document the integrated application in the [as-is dependency graph](../../docs/architecture/as-is-dependency-graph.md), separating direct .NET project references from local Compose service relationships. Keep a [source-controlled OpenAPI 3.0 description](../contracts/operational-health.openapi.json) of the two existing health GET operations. Verify path, method, status, JSON shape, and safe vocabulary against the built application with fixtures and controlled readiness outcomes. Do not serve Swagger/OpenAPI, change production routes or middleware, add a runtime dependency, or make live calls.

**`DEV-08` completion update (18 November 2026):** The four bounded operations scenarios are complete. `AT-OPS-01` proves an operator-only correlated lifecycle projection, `AT-OPS-02` proves controlled diagnostic redaction-by-dropping, `AT-OPS-03` proves separate Web liveness and database/worker readiness, and `AT-OPS-04` proves observed-or-unavailable lifecycle evidence. Their feature PRs passed the hosted verification and quality gates, including the disposable PostGIS categories. This completes the P0 operations slice, not provider-specific readiness, multi-worker composition, deployed telemetry, or deployment.

**`DEV-02B` update (12 November 2026):** The owner approved an explicitly configured fixture-demo onboarding exception. It is fail-closed unless both `DemoRegistration:Enabled=true` and seeded fixture identity are present. The route creates only a Buyer role with a server-generated `demo-org-*` private organisation identifier, never accepts a role or existing organisation value, signs the user in only after the identity transaction succeeds, and redirects only to the existing protected selection route. It remains distinct from production/open registration: no email, recovery, lockout, invitation, role administration, Identity migration, deployment configuration, or live-provider capability is implied.

**`DEV-02C` update (16 November 2026):** The Docker fixture profile already stores operational selections/orders and Identity users in separate PostgreSQL databases on the persistent `postgis-data` volume, while cookie-protection keys use `web-data-protection`. The missing continuity was cookie intent: login and registration always requested a session-only ticket. Both forms now expose an explicit `Keep me signed in on this device` choice. Opt-in tickets use the configured 30-day sliding lifetime and HttpOnly/SameSite=Lax protection; unchecked submissions remain browser-session cookies. Authenticated navigation adds an antiforgery-protected POST sign-out. Focused tests prove persistent versus session-only headers, sign-out, and later password re-login to the stored Identity record. A single reset-heavy test ran only against an isolated `darkvessels_test` container on alternate port `55429` because an SSH tunnel owned `54329`; a newly authenticated client saw the order created by the earlier checkout session. This is local persistence/session evidence, not plaintext credential storage, browser password-manager behavior, production Identity migration, backup/restore, or deployment proof.

**Exit criterion:** A seeded fixture user or newly registered fixture-demo Buyer can sign in, choose an AOI/date, receive an offer, complete the mock purchase, follow fulfilment, and view a labelled result on the map. This is the core presentation baseline.

### Phase 3 — Presentation-safe deployment and quality evidence

**Goal:** Make the fixture MVP reliable to demonstrate and easy to explain.

**Owner-present condition:** Begin this phase only in a session where the project owner is present to review and approve each CI/CD, deployment-YAML, secret/configuration, and Hetzner action before it happens.

The early verification workflow is intentionally an exception to timing, not a substitute for this phase's exit criteria. Phase 3 still begins only after the Phase 2 fixture-MVP exit criterion is met.

- For QR-16, use the existing solution-wide `dotnet format --verify-no-changes` step with SDK rule IDE0059 at warning severity. Verify that a temporary overwritten assignment fails with IDE0059 and that the unchanged solution passes after removing the probe. Preserve the Release warning policy.
- Run the default test suite in CI with no live credentials or internet dependency.
- Run focused PostGIS integration tests and a small fixture-mode browser suite.
- Validate and refine the implemented map-first shell, compact accessible navigation, and responsive workflow panels through controlled browser evidence without weakening fixture, ownership, or no-network constraints.
- Produce safe logs, health/readiness checks, status/provenance evidence, and the agreed performance measurements where available.
- Deploy the fixture-mode stack reproducibly to Hetzner and document start, verify, stop, and restart procedures.
- Prepare the presentation path and a backup local/container demonstration path.

The [QA-MUT-01 pilot](#qa-mut-01) measures sensitivity to date validation changes locally. It adds no CI gate.

**Exit criterion:** The P0 fixture flow can be demonstrated from a clean, repeatable deployment with evidence for tests, roles, lifecycle, and operations.

**`UX-01`/`UX-02` update (12 November 2026):** The project owner requested a full-page map-first experience with compact navigation. The resulting [map-first web experience](map-first-web-experience.md) specifies and now locally implements a public global map overview, an always-discoverable menu, role-aware rendered links, responsive workflow/map styling, fixture/simulated labelling, and no-JavaScript/tile fallback text. It does not add a browser live-mode control, an order browser for operators, a generic checkout path, external data access, or browser-test evidence.

**`UX-03` update (12 November 2026):** The now-implemented protected `/orders` index reuses the canonical `RequestingUser` and `PurchaseOrderReadService` visibility boundary. Buyer receives only own summaries; Maritime Analyst receives same-organisation summaries; Platform Operator receives neither the route nor an order-navigation link. The index projects only an order link, collection, fixture source mode, lifecycle state, and acquisition timestamp. It adds no owner/organisation/selection/confirmation/correlation/preview data, generic checkout, bulk action, or browser proof; controlled browser and viewport evidence remain `DEV-10`.

**`UX-04` refinement (12 November 2026):** The authorised new-selection route is a full-viewport, bounded non-wrapping map with a locked North Atlantic/European operating scale, compact native date/collection request controls, a small enhanced-only `Load a demo request` fixture prefill, and contextual non-hover-only candidate-area actions. The demo remains the exact single-offer `selection-valid-s1` fixture. The form now states the 31-inclusive-day maximum and client enhancement mirrors the server policy: missing, malformed, reversed, or over-limit dates keep the bottom rail disabled and receive visible focusable guidance, while the contextual action remains usable once an AOI exists. A valid `Review purchase details` step requires `Continue to purchase`. Exact named fixture cases remain authoritative; after an exact miss, another valid fixture-mode request gets one deterministic selection-bound demonstration option per requested collection. One collection therefore opens `/selections/{id}/purchase`, while multiple options and the explicit named no-offer fixture retain Available data. Generated option metadata is server-trusted and uses the safe `no_data` outcome, with no live call or fixed Denmark preview for an arbitrary AOI. Purchase data contains the only payment notice and `Confirm purchase` creates the existing order and returns to `/orders`. Its fixed Back parent is New data request. This adds no role, ownership, payment, or live-data capability; controlled browser/viewport/assistive-technology evidence remains `DEV-10`.

### Phase 4 — Controlled live Copernicus enhancement

**Goal:** Add real bounded imagery without endangering the stable fixture demonstration.

1. Enable the live provider only via server-side configuration and credentials.
2. Begin with a conservative Sentinel-1 path; add Sentinel-2 only if the live flow remains on schedule.
3. Query by the selected AOI/time/collection, record provenance, and request a small rendered/clipped preview rather than a native product.
4. Classify no-data, timeout, provider, and configuration outcomes safely.
5. Keep live checks opt-in and separate from the default test suite.

**`DEV-09A` update (12 November 2026):** The first implementation step is deliberately offline: a typed provider-neutral contract carries the selected WGS84 AOI, inclusive date range, Sentinel-1 collection, and effective request limits; a fail-closed policy prevents provider construction unless canonical live mode, explicit enablement, and complete server-side credentials are all present. It has no endpoint, HTTP client, configuration binding, credential value, or live request, and it does not alter fixture composition.

**`DEV-09B` update (12 November 2026):** The project owner has verified a CDSE account and enabled 2FA; neither an OAuth client nor credential value is recorded in the repository. Both local server projects now have non-secret .NET User Secrets identifiers, and the composition roots calculate only credential presence before registering the existing fail-closed live policy. They still validate the fixture-only source policy and register no HTTP client, provider adapter, endpoint, live test, or browser capability. The owner must explicitly approve the next external-service boundary before an OAuth client, credential value, provider endpoint, or opt-in live check is introduced.

**`DEV-09C` update (12 November 2026):** An unregistered, offline terminal-outcome bridge now applies only typed `no_data` and closed provider-failure outcomes to an already-acquiring, exact-`live` investigation. It reuses the existing safe diagnostic recorder, so all six provider failure kinds map only to the established allow-listed category and message code. Fixture, queued, and already-terminal investigations do not contact the injected provider. A typed provider success deliberately throws without persisting a result because preview storage, provenance persistence, and safe presentation remain a separate design boundary. This slice has no endpoint, HTTP client, credential value, source-policy change, Worker/Web registration, external request, or live test.

**`DEV-09D` update (13 November 2026):** CDSE dashboard access is now resolved, and the project owner has created a backend OAuth client; its identifier and secret exist only in the local Worker User Secrets store and no value is recorded in source, tests, or evidence. An unregistered `CopernicusDataProvider` now implements the bounded Sentinel-1 catalogue portion of the provider contract: it exchanges client credentials at the fixed CDSE token endpoint, caches and invalidates bearer tokens safely, posts at most 512 trusted AOI positions and a 64 KiB request containing the inclusive fractional-second date interval, `sentinel-1-grd` collection, and maximum-offer limit to the fixed catalogue endpoint, bounds response sizes, and maps only validated sanitised metadata or closed diagnostic kinds. It validates token/source-identifier characters, root/item/collection identity, 4- or 6-value bounding boxes, and AOI overlap; token-endpoint `400` is an authentication/configuration outcome, and a catalogue `401`/`403` invalidates the matching cached token. Its preview-acquisition method deliberately returns a closed configuration failure without network contact. Focused offline provider tests passed `36`. The explicitly authorised no-redirect `Category=LiveCopernicus` check then passed `1` test with `0` failures: CDSE accepted OAuth and returned exactly one sanitised Sentinel-1 offer for the fixed AOI/date request in `823 ms` (`1.3023 s` overall test command). Its output contained no credential, token, source identifier, or raw payload. The adapter remains absent from Web and Worker composition, fixture mode remains the default, and no preview, Process API, provenance persistence, confirmed-order wiring, or customer live flow is claimed.

**`DEV-09E` update (13 November 2026):** The still-unregistered adapter now implements one bounded Sentinel-1 GRD Process API preview path. Catalogue requests are fixed to IW dual-polarisation, high-resolution products, and acquisition accepts only a selected offer whose UTC acquisition day remains in the trusted date range and whose validated bounding box overlaps the original AOI. The server requires the trusted bounds to admit the fixed output and then emits a 256×256 VV/data-mask evalscript request with IW/DV, high resolution, most-recent mosaicking, gamma-zero ellipsoid backscatter, orthorectification, and Copernicus 30 m DEM processing. It accepts only a response of at most 2 MiB containing the two regular TAR members `default.png` and `userdata.json`; extra, duplicate, linked, missing, malformed, wrong-type, oversized, or provenance-mismatched content fails closed. Returned metadata must identify only the exact selected source and timestamp and must prove at least one valid rendered pixel; zero valid pixels or zero products becomes typed no-data, while an undocumented `204` fails as malformed. A filesystem preview store validates and canonically re-encodes exact 256×256 RGBA PNG chunk framing, CRCs, IDAT/zlib scanlines, dimensions, and end-of-file before publication, writes atomically with private permissions beneath an injected root, and returns only a random `preview://v1/...` reference rather than a local path. The focused provider/process/storage suite passed `97` tests. A separately gated final live preview check passed and produced one canonical 256×256 PNG of `28,668` bytes in `1,120 ms`; its temporary store was removed afterward and no image was committed. This proves bounded Process rendering and opaque local storage only. The adapter remains absent from Web and Worker composition; no customer live order, result/provenance persistence, live result page, deployment, native product download, or Sentinel-2 support is claimed.

**`DEV-09F-A` update (16 November 2026):** An unregistered persistence-only outcome processor now accepts only a tracked `PurchaseOrder` and its matching persisted `DataSelection`; trusted provider limits are constructor-injected, and the Sentinel-1 acquisition request is reconstructed internally rather than accepted from a caller. Before provider contact it verifies order/investigation/selection linkage, matching organisation, exact live source modes, one matching collection, an inclusive range of at most 31 days containing the selected acquisition date, and a valid hole-free SRID-4326 AOI. Order ownership may correctly differ when a same-organisation Analyst purchases a visible Buyer selection. Typed no-data and closed failure outcomes use the established lifecycle paths. A success can persist only through the live-result factory, which accepts the approved opaque result/reference grammars, safe source-identifier characters, UTC provenance copied from the immutable selected offer, the fixed non-detection summary, and no fixture marker set or fixture outcome. An isolated synthetic-provider PostGIS round trip passed on a separately named loopback container without touching the existing demo database. This is controlled persistence-seam evidence only: no real CDSE result was persisted, and the processor/provider remain absent from Worker/Web composition, confirmed customer-order forwarding, customer result presentation, migrations, deployment, native download, and Sentinel-2 scope.

**`DEV-09F-B` update (16 November 2026):** The operational PostGIS context now has an immutable pre-live baseline migration (`20261116143713_InitialOperationalSchemaBaseline`) followed by a narrowly scoped nullable-field migration (`20261116143740_AllowLiveSourceSpecificNulls`). A separately invoked, unregistered adopter fingerprints the baseline migration's own target model and product version, then verifies all six managed tables, their permanence and row-level-security flags, exact columns/types/nullability, key deferrability/validation, index method/readiness/validity, foreign-key target/update/delete/match/validation metadata, defaults, and generated/identity flags inside a serializable advisory-locked transaction before it can create the baseline history entry for an older `EnsureCreated` schema. Unknown drift or history fails closed. On the separately named `darkvessels_migration_test` loopback database at the required port `54349`, `29` focused tests used frozen pre-migration DDL independent of the migration classes/current model to prove empty-to-latest migration, exact legacy adoption, seeded fixture-row survival through the nullable delta, live rows with null fixture-only fields, repeat application, schema/index/constraint/table-persistence/RLS drift rejection, target/port rejection, a safe fixture-only downgrade, refusal to restore fixture-only `NOT NULL` after live rows exist, and refusal to remove the adopted baseline. Web and Worker do not auto-run or register this procedure. The explicit Migrator later added the reviewed `--adopt-legacy-baseline` switch: it rejects unknown arguments before database access, invokes the guarded adopter only when that exact switch is supplied, then applies migrations and emits fixed safe status text. It remains a planned-downtime procedure after target, backup, and schema review; direct EF update is for empty or already migration-managed databases only, never an old `EnsureCreated` database before guarded adoption. No running demo or production database was upgraded. The next bounded slice is an unregistered confirmed-live-order Worker transaction, followed by source-aware authorised presentation. Opt-in live composition still waits for preview cleanup/retention and poison-work quarantine decisions.

**`DEV-09F-C` update (17 November 2026):** An unregistered `ConfirmedLiveOrderWorkerTransaction` now claims one exact-`live`, `Queued` persisted investigation in a short PostgreSQL `FOR UPDATE SKIP LOCKED` transaction, saves the `Acquiring` transition and event, and commits before controlled provider I/O. It then fresh-loads the confirmed order, selected offer, linked selection, and lifecycle events in a new context; the existing strict outcome processor reconstructs the bounded request from that trusted state and persists typed success, no-data, or closed failure through one terminal `SaveChanges` transaction. Two workers cannot call the provider for the same row, and later delivery is a no-op once the claim is durable. Cancellation, an untyped provider exception, or terminal persistence failure leaves the work `Acquiring` and does not invoke an automatic replay. The later `DEV-09F-E` compensation slice narrows only the successful-preview persistence-fault case; retention and poison-work quarantine remain later decisions. The adapter and transaction remain absent from Web/Worker composition, fixture mode remains default, no real request ran, and no live customer result is presented.

**`DEV-09F-D` update (17 November 2026):** The already protected result route is now source-aware for a persisted successful live result. It renders a distinct live Sentinel-1 heading, selected safe provenance, timing, fixed non-detection summary, and an explicit no-vessel-analysis notice; fixture-only simulated markers and fixture labelling are absent. It never serialises the opaque result ID or `preview://v1/...` reference. The existing fixture-only preview provider deliberately returns the same safe `404` for a live preview: no live filesystem store, provider adapter, credential, token, or customer-controlled path is registered into Web composition. Focused ordinary HTTP and fresh disposable-PostGIS tests prove Buyer-own and same-organisation Analyst access plus an unowned Buyer `404`. Live order creation/forwarding, actual live preview delivery, compensation/retention, poison-work quarantine, production upgrade, deployment, native download, and Sentinel-2 remain separate work.

**`DEV-09F-E` update (17 November 2026):** The unregistered worker now performs one narrow best-effort compensation if a provider success has stored a preview but the terminal database save fails. `IProviderPreviewStore.DeleteAsync` accepts only the existing exact lowercase opaque `preview://v1/{64-hex}.png` grammar; the filesystem implementation rechecks the private non-reparse root, refuses missing or symlink paths, and deletes only that single validated file. The worker calls it without the caller cancellation token so database cancellation cannot strand an already-created asset; a cleanup error is recorded only as a fixed safe warning and cannot mask the original persistence error. The claim remains `Acquiring` and no later worker call replays the provider. Persisted successful result previews are deliberately retained, and configurable retention/expiry automation remains `P1-03`; malformed/poison-work quarantine and all application composition remain separate. Focused filesystem and fresh disposable-PostGIS tests prove deletion isolation, unsafe-reference/symlink refusal, compensation after a controlled terminal-save fault, no duplicate provider call, and preservation of the original persistence fault when cleanup itself fails.

**`P1-01` update (17 November 2026):** The unregistered confirmed-live worker now accepts an explicit bounded retry policy: `ProviderUnavailable`, `RequestTimedOut`, and `RateLimited` may be retried at most twice, after 30 seconds and then 60 seconds. `RequestRejected`, authentication/configuration, malformed-response, and every exhausted retry remain terminal safe failures. A scheduled retry returns the investigation from `Acquiring` to `Queued`, persists its allow-listed failure category/code, durable retry count, and `NextAttemptAtUtc`, and creates no result or terminal evidence. The claim query and domain transition both refuse a retry before that due instant; a later terminal result retains the durable retry count in its performance evidence. The migration adds only those retry fields and index and refuses a downgrade that would discard recorded retry state. Domain, policy, component, worker-transaction, and migration tests cover the schedule, classification, due-time, exhaustion, no-replay, and downgrade guard. The transaction and policy remain absent from application composition: this is reliability-seam evidence, not live customer processing or a hosted queue service.

**`P1-03` update (17 November 2026):** The retention boundary is deliberately restricted to stale private staging names created by the filesystem preview store: exact `.preview-{32-lowercase-hex}.tmp` files older than the injected 24-hour maximum age. A corresponding unregistered recurring worker uses a one-hour sweep interval. It ignores final `preview://v1/{64-hex}.png` files, unknown names, directories, and reparse points, so successful opaque previews and their persisted result metadata remain retained. Each attempted sweep persists a separate path-free audit with UTC time, cutoff, aggregate counts, and fixed `completed` or `cleanup_failed` outcome; I/O/access faults become only the latter audit and never mutate an investigation. The audit table and index have a guarded downgrade. Filesystem, policy, worker-scheduling, audit-cycle, successful-investigation-preservation, and migration tests cover the boundary. The filesystem store, cycle, and worker are not registered in current Web/Worker composition, so this is controlled retention automation rather than a customer live-preview or production-storage claim.

**`DEV-11A` update (16 November 2026):** A local predeployment container slice now packages Web, Worker, and PostGIS as separate long-running services and adds a one-shot Migrator maintenance image. Multi-stage builds keep the SDK out of runtime images; locally measured sizes were `83 MiB` for Web and `55 MiB` each for Worker and Migrator. The application containers run as non-root with read-only filesystems, dropped capabilities, bounded temporary storage/resources/logs, and separate data/egress networks; the PostGIS wrapper explicitly runs as `postgres` and publishes no host database port. The explicit Migrator applies the operational chain and now exposes the guarded legacy adoption only through the reviewed `--adopt-legacy-baseline` argument, so Web and Worker still never auto-migrate. A fresh isolated Compose run applied migrations twice, started distinct Web/Worker/PostGIS containers, returned healthy liveness/readiness, and preserved Worker/PostGIS while Web alone was restarted. An independent CI `Containerize` job builds and checks this topology, image ceilings, non-root/runtime-only properties, explicit migration, and disposable health; PR `#39` revision `b912426` passed that hosted job together with Verify, Sonar analysis, and the published quality gate. Registry, immutable digest, Hetzner/TLS/firewall/secret injection, backup/restore, rollback, encrypted Data Protection keys, and production least-privilege role evidence remain owner-present `DEV-11` work; this update is not a deployment claim.

**Exit criterion:** A bounded live order either produces a provenance-labelled preview or a correct safe terminal outcome. The fixture demo remains unaffected if the provider is unavailable.

**Outbound contract review:** The separate [outbound OpenAPI projection](../contracts/copernicus-sentinel-hub.openapi.yaml) documents only the Copernicus Data Space operations the bounded adapter calls when explicitly enabled. Check the projection against the adapter, offline tests and official provider references. Distinguish the adapter’s own limits and outcome mapping from vendor guarantees. Do not register the adapter, enable live mode, change authentication, or access the provider.

### Phase 5 — Follow-up scope only if time remains

- Completed: bounded retry and repeated-delivery hardening.
- Completed: formal performance-comparison view/report.
- Completed: private temporary-file staging retention seam.
- Completed: persisted maritime-analyst operational review.
- Curated fixture-AIS matching only if its demo labelling stays unambiguous.

## 6. Suggested eight-week rhythm

This is a planning guide, not a replacement for phase exit criteria.

| Period | Focus | Safe outcome |
| --- | --- | --- |
| Week 1 | Phase 0 test-first design and Phase 1 foundation. | Early .NET go/pivot decision. |
| Weeks 2–4 | Fixture-mode MVP vertical slices. | End-to-end fixture workflow exists before external-data risk. |
| Week 5 | Finish result/map/diagnostics and strengthen tests. | Presentation-safe fixture MVP. |
| Week 6 | Owner-present CI and reproducible Hetzner deployment, once the fixture MVP is ready. | Deployable, demonstrable baseline. |
| Week 7 | Controlled live Copernicus and performance evidence. | Real-data enhancement without dependency on it for the demo. |
| Week 8 | Buffer, defect fixes, report evidence, and presentation rehearsal. | Reliable hand-in/presentation. |

If a phase exits late, cut in the documented scope-cut order rather than starting additional work in parallel.

## 7. Thesis evidence and logbook discipline

The final thesis/report is the primary deliverable. DarkVessels is the controlled environment through which we collect evidence about the revised assignment question: how a distributed, container-based platform can be reconstructed, quality-assured, automated, deployed, and maintained in an isolated test environment.

### Evidence streams to collect continuously

| Thesis theme | Evidence to capture while building |
| --- | --- |
| Reconstruction and architecture | Historic principle reused, selected .NET design, alternatives considered, scope exclusions, architecture decision consequences. |
| Software quality and TDD | Acceptance scenario IDs, red-green-refactor examples, test reports, regression findings, coverage/quality measures where meaningful, and limitations. |
| Integration quality | Web ↔ database ↔ worker ↔ provider interactions, known failure cases, correlation IDs, and corrections. |
| Reproducible infrastructure | Compose topology, image versions, service roles, migration state, local/test/server configuration matrix, and start/restart verification. |
| Configuration and secrets | Redacted configuration design, environment separation, secret injection/rotation decisions, and proof that secrets are not committed or logged. |
| CI/CD | Workflow definition, triggers, checks, durations, image tags/digests, quality gates, deployment outcome, and failed-run learning. |
| Headless Hetzner deployment | Redacted server topology, remote health/readiness results, deploy/rollback/start/stop procedure, and recovery observations. |
| Performance, stability, and monitoring | Bounded-request protocol, inputs, timings/bytes/product counts, worker outcomes, health data, failures/no-data cases, and measurement limits. |
| Critical reflection | Rejected options, defects, deviations, risks, remaining limitations, and what a production-scale system would require. |

### Rules for credible evidence

1. Record the event while it is fresh. Do not manufacture a polished retrospective result later.
2. Separate **plan**, **implementation**, **observation**, and **interpretation**. Only observed results may be presented as results.
3. Link each entry to safe artefacts: commits, test reports, CI runs, redacted configuration, screenshots, logs, deployment checks, or measured datasets.
4. Record failures and inconclusive runs; they are valid evidence for quality and DevOps discussion.
5. Never place credentials, access tokens, personal data, real hostnames, or unredacted server configuration in the logbook or report evidence.
6. Record AI assistance as assistance, together with how the resulting decision/code/test was independently checked. AI output is not evidence until verified.

## 8. Why this shape is appropriate

The historic thesis showed that AOI-filtered source queries, durable lifecycle/provenance, a web/worker boundary, containers, CI, and Hetzner deployment are useful principles. It also showed the cost of carrying heavy image-processing dependencies, multiple unnecessary services, and insufficient integration testing.

DarkVessels retains the principles but removes the historical product-specific complexity. That makes it a credible reconstruction of the **technical workflow**, not a reimplementation of the startup product.

## 9. Reference material

- [Validated product specification](specs.md)
- [Task backlog](tasks.md)
- Historic thesis (external reference held by the owner)
- [.NET support policy](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)
- [Razor Pages](https://learn.microsoft.com/en-us/aspnet/core/razor-pages)
- [Hosted services / Worker Service](https://learn.microsoft.com/en-gb/aspnet/core/fundamentals/host/hosted-services?view=aspnetcore-10.0)
- [EF Core spatial data](https://learn.microsoft.com/en-us/ef/core/modeling/spatial) and [Npgsql NetTopologySuite mapping](https://www.npgsql.org/efcore/mapping/nts.html)
- [ASP.NET Core integration tests](https://learn.microsoft.com/en-us/aspnet/core/testing/integration-testing)

## QA-MUT-01

Run the [diagnostic specification](../../docs/testing/test-strategy.md#qa-mut-01) with an opt-in local runner, isolated tool directory and exact Domain-relative mutation filter. Use the existing Domain.Tests project, retain local reports and index reviewed evidence. [Task and verification](tasks.md#qa-mut-01)

## UX-05 · Map accessibility

Preserve the labelled region and status semantics on home and selection using native HTML. Use labelled figures for the two Leaflet composites so links and marker controls remain accessible. Keep read-only navigation settings separate from marker keyboard activation. Verify with fixture Razor responses, deterministic client tests and a local browser with external tiles blocked. Preserve safe marker text, permission boundaries and no-script alternatives.

## Change 002 — Live preview checkout

Approved 18 December 2026. Follow the [change plan](../changes/002-live-preview-checkout/plan.md) for US-04/05/07/11/12. The order detail replaces the post-confirmation index redirect. Prior evidence describes the earlier release.

## [Two-click selection](../changes/003-rectangle-selection/specs.md)

Use geographic anchors and current Leaflet projection for inward snapping. Submit the same closed Polygon through existing validation.

## Saved scene viewer

See [change 004](../changes/004-scene-viewer/plan.md) for US-07 AC5. See [change 006](../changes/006-scene-viewer-controls/plan.md) for dragging, resize and reset.

## Optical previews

Follow [change 005](../changes/005-sentinel-2-preview/plan.md). Enable optical explicitly on Web and Worker using SourcePolicy:Sentinel2Enabled in live mode only. Persist nullable tile cloud percentage with the selected offer.
