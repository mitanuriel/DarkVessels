# DarkVessels — Task Backlog

**Status:** Planning backlog\
**Purpose:** Track the work needed to turn the validated specification into a tested, deployable MVP.

**Related documents:** [validated product specification](specs.md) · [technical plan](plan.md) · [P0 traceability matrix](../testing/traceability.md) · [P0 acceptance-test catalogue](../testing/acceptance-catalogue.md) · [fixture contract](../testing/fixture-contract.md) · [test strategy](../testing/test-strategy.md)

## Working rules

1. This is a living execution backlog, not a second product specification.
2. No implementation task may begin before **Gate A — plan approval** is passed.
3. Each implementation slice follows TDD: specify the relevant acceptance tests first, make them pass in fixture mode, then add only the production behaviour required.
4. A task may not expand the validated scope without changing [specs.md](specs.md).
5. Each completed planning, quality, integration, CI/CD, deployment, performance, or incident task must update the [thesis evidence logbook](../thesis/logbook.md) and, where relevant, the [evidence index](../thesis/evidence-index.md).
6. CI/CD workflow YAML, deployment-specific Docker/Compose configuration, secret provisioning, and Hetzner work require an owner-present, explicitly approved session. On 11 November 2026, the owner approved the narrow early `CI-01` verification workflow; it is not deployment configuration and does not mark Phase 2 or `DEV-10` complete. The local `compose.test.yml` PostGIS harness remains a test-only profile.
7. Every task and vertical slice follows the mandatory [test-first delivery routine](delivery-routine.md): readiness, feature branch from `develop`, red-green-refactor, relevant local proof, factual evidence, commit/push, feature PR to `develop`, passed CI/Sonar checks, then a separate verified release PR from `develop` to `main`.

## Status legend

| Status | Meaning |
| --- | --- |
| Approved | A decision or gate has been explicitly validated. |
| Done | Meets its definition of done. |
| In progress | Active implementation work that has not met its definition of done. |
| In review | Research/design is underway; it has not been validated as a decision. |
| Ongoing | Recurring work that must be maintained throughout the project. |
| Ready | Can begin now. |
| Planned | Agreed future work, not yet ready. |
| Blocked | Waits for a dependency or decision. |
| Parked | Deliberate P1/P2 scope; not required for the MVP. |

## Phase 0 — Test-first design (no production behaviour)

| ID | Task | Specification trace | Depends on | Status | Definition of done |
| --- | --- | --- | --- | --- | --- |
| DOC-01 | Split the validated baseline into specification, plan, and task documents with cross-links. | All | — | Done | `specs.md`, `plan.md`, and `tasks.md` exist; the old combined baseline is no longer a competing source of truth. |
| INF-00 | Initialise the DarkVessels source home with local Git, a classic .NET solution, repository hygiene, and project orientation. | Project foundation | DOC-01 | Done | `DarkVessels.sln`, `.gitignore`, and `README.md` exist; the local baseline is committed and contains no premature production application. |
| THS-01 | Establish the thesis evidence logbook and evidence index. | Revised assignment focus; all P0 | DOC-01 | Done | A factual logbook template and thesis-theme evidence map exist; no runtime result is invented. |
| THS-02 | Capture and index factual evidence continuously while the platform is planned, built, tested, deployed, and evaluated. | All | THS-01 | Ongoing | Every completed relevant task links to a logbook entry and supporting safe artefacts. |
| TDD-01 | Create a traceability matrix: user story → functional/quality requirement → acceptance scenario → implementation slice → evidence. | All P0; QR-01, QR-07 | DOC-01, THS-01 | Done | Every P0 story and functional requirement has a row and planned evidence. |
| TDD-02 | Turn every P0 acceptance criterion into a technology-neutral acceptance-test catalogue, including failure and access-denial cases. | US-00, US-01 to US-05, US-07, US-09, US-11, US-12, US-14 to US-16; QR-01, QR-12, QR-14, QR-15, QR-17 | TDD-01 | Done | Scenarios have stable IDs, clear inputs/outcomes, fixture/live classification, and no hidden implementation assumptions. |
| TDD-03 | Define versioned fixtures: users/roles, organisations, GeoJSON AOIs, dates, offers, previews, markers, statuses, and safe errors. | US-00 to US-05, US-07, US-11, US-12, US-14, US-16; QR-02 to QR-05 | TDD-02 | Done | The fixture contract supports the first end-to-end P0 slice without a network call. |
| TDD-04 | Define the test layers and source policy: domain, real PostGIS integration, browser, and opt-in live checks; document request/performance bounds. | All P0; QR-02 to QR-10 | TDD-02 | Done | Each scenario has a test layer and the live/fixture boundary, limits, and evidence strategy are documented. |
| TDD-05 | Decide whether Sentinel-2 remains after the conservative Sentinel-1 live path is working. | US-01, US-04, US-12 | TDD-04 | Blocked | A documented decision notes the impact on fixtures, live integration, and performance evidence. |

## Phase 1 — Technical planning and architecture

| ID | Task | Specification trace | Depends on | Status | Definition of done |
| --- | --- | --- | --- | --- | --- |
| ARC-01 | Select the lean .NET stack against testability, Hetzner deployment, learning value, and project time. | All P0; QR-02 to QR-04, QR-13 | DOC-01 | Approved | `.NET`, Razor Pages, Leaflet, Identity, EF Core/Npgsql/PostGIS, one Worker Service, fixture/live provider boundary, Docker Compose, and Hetzner are recorded in `plan.md`. |
| ARC-02 | Design the minimal domain model and ownership rules for user, organisation, role, selection, offer, order, investigation, result, provenance, and operational review. | US-00, US-01, US-05, US-07, US-11, US-13 | TDD-02 | Done | A model and ownership matrix support all P0 behaviours and no cross-organisation disclosure. |
| ARC-03 | Design the async lifecycle and provider boundaries, including `queued -> acquiring -> processing -> succeeded/no_data/failed`. | US-03, US-04, US-05, US-09; FR-04 to FR-06 | TDD-02 | Done | State transitions, terminal behaviour, errors, idempotency approach, and test seams are documented. |
| ARC-04 | Design the fixture contract, live-Copernicus adapter contract, provenance model, and result-storage policy. | US-03, US-04, US-07, US-12 | TDD-03, TDD-04 | Done | Contracts define success, no-data, invalid request, auth/configuration error, rate limit, timeout, and malformed response. |
| ARC-05 | Design authentication, organisation isolation, role permissions, configuration, secret handling, and log redaction. | US-00, US-04, US-09, US-11; FR-15, FR-18, FR-23 | TDD-02 | Done | Permissions and sensitive-data rules are testable and documented. |
| ARC-06 | Design map/AOI validation, offer selection, simulated checkout, and result-map flows. | US-01, US-02, US-07, US-11, US-12, US-14 | TDD-02, ARC-02 | Done | Screen/endpoint flow identifies validations, errors, and needed fields without adding scope. |
| UX-01 | Specify the map-first application shell, accessible role-aware navigation, responsive workflow panels, and no-network map fallback. | US-15; FR-25, FR-26; QR-17 | ARC-05, ARC-06 | Done | [Map-first web experience](../architecture/map-first-web-experience.md), product requirements, traceability, acceptance scenarios, and planning evidence define the visual direction and safety boundaries without claiming UI/browser implementation. |
| ARC-07 | Design observability, health/readiness, performance measurements, deployment topology, and Hetzner verification procedure. | US-09; QR-09, QR-10, QR-13 | TDD-04 | Done | Metrics/events, checks, configuration, deployment steps, and verification evidence are defined. |

## Gate A — Plan approval

Implementation begins only after these are approved:

1. minimal .NET architecture;
2. request bounds and conservative Sentinel collection scope;
3. test-first strategy and fixture/live separation;
4. security and organisation-boundary design; and
5. deployment and operational-evidence plan.

Gate A was approved by the project owner on 2 November 2026. The approval record is in [Gate A review](../architecture/gate-a-review.md).

## Phase 2 — P0 MVP implementation slices

All tasks below are blocked until Gate A passes. Their ordering is intentional: each slice leaves the platform in a more demonstrable state.

| ID | Task | Specification trace | Depends on | Status | Definition of done |
| --- | --- | --- | --- | --- | --- |
| DEV-01 | Build the .NET test foundation: one test runner, deterministic fixtures, test-only provider controls, actual PostGIS integration environment, and Worker Service boundary. | US-03; QR-02 to QR-05 | Gate A | Done | Default tests make no network calls; the fixture processor has a red → green history and one queued fixture job reaches its expected persisted terminal outcome. A hosted Worker Service and concurrent claim hardening remain later work. |
| FND-02 | Prove the deliberately narrow persisted-resource access seam required by the foundation gate, using seeded buyer/analyst contexts rather than full sign-in/UI scaffolding. | US-00; FR-18; FR-23; QR-12; QR-14 | DEV-01 | Done | Real-PostGIS tests prove buyer-own visibility, same-organisation analyst visibility, cross-organisation non-disclosure, and no operator customer-selection access. Authentication/session mechanics and operator diagnostics remain `DEV-02`/`DEV-08` work. |
| FND-01 | Run and record the one-week .NET foundation safety gate. | All P0; QR-01 to QR-05, QR-12, QR-14 | DEV-01, FND-02 | Done | The four narrow proofs pass. The explicit result is to continue .NET for the fixture-mode MVP; this is not full P0, production, or deployment readiness. |
| DEV-02A | Prove the authenticated persisted-selection access foundation: cookie → trusted access context → server-side filter → safe HTTP response. | US-00; FR-18; QR-12; QR-14 | FND-01 | Done | The fixture web and opt-in PostGIS tests together prove buyer-own and same-organisation analyst selection reads, indistinguishable unknown/unowned `404` responses, and operator route denial. This is one resource/read boundary, not all role-controlled records or flows. |
| DEV-02 | Implement sign-in, organisation ownership, and role enforcement. | US-00; FR-18, FR-23; QR-12, QR-14 | FND-01 | Done (functional slice) | Fixture Identity tests prove cookie sign-in, Buyer/Analyst session access, safe Operator denial, and a canonical `RequestingUser` derived only from trusted session claims. Real-PostGIS HTTP tests prove Buyer-own/Analyst-same-organisation selection, order, and result visibility; safe unknown/unowned `404` paths; and an anonymous visitor's valid-antiforgery attempts to create a selection, confirm checkout, or view an order/result all challenge to sign-in without changing the selection/order/investigation/result counts. Browser acceptance, production Identity migration/round trips, registration, recovery, and lockout remain separate work. |
| DEV-02B | Implement fixture-only demo registration and automatic protected-map entry. | US-16; FR-27; QR-01, QR-03, QR-12, QR-14 | DEV-02 | Done (implementation slice) | Focused Web integration tests prove the disabled route/link, safe form, exactly-one valid Buyer-only persistence with a server-generated private organisation identifier, automatic cookie session and `/selections/new` redirect, duplicate/malformed/anti-forgery/role-unavailable/unauthenticated no-create outcomes, ignored client-supplied role/organisation fields, and authenticated-user refusal. The full default and disposable PostGIS regression suites pass locally. PR #31 then passed Verify, SonarQube Cloud Analyze, and the published quality gate before merging to `develop` at `327d203`; no `main` promotion occurred. The implementation remains fixture-only and adds no client-selectable role/existing organisation, production Identity migration, email, recovery, lockout, invite, external identity, live provider, or deployment capability. |
| DEV-03 | Implement map-based AOI/date/collection selection and configured-bounds validation. | US-01, US-02; FR-01, FR-02, FR-19 | DEV-02A | Done (functional slice) | Typed date/AOI/collection validation, the Leaflet click-to-GeoJSON input map, durable creation service, and a read-only AOI review-map contract are implemented. A valid form submission passes only trusted identity plus typed values to the service; it derives ownership, snapshots the fixture-only server source policy, checks topology/geographic area through PostGIS, then writes one SRID-4326 selection and redirects to review. A fresh local PostGIS run proves the durable valid-create path (including trusted ownership, `text[]` collections, and fixture source mode), safe no-write paths for self-intersecting and over-area AOIs, and persisted Buyer/Analyst review-map/`404` access routes. The input map retains a labelled keyboard-operable GeoJSON alternative with linked instructions/status; unavailable pointer controls start disabled. The review map is generated only after the same server-side visible-selection lookup and serializes a narrow numeric GeoJSON Polygon; it has no edit/data endpoint. The approved Phase 3/`DEV-10` browser suite remains required for the complete sign-in-to-result journey and accessibility evaluation; its absence is not represented as a passing browser result. |
| DEV-04 | Implement deterministic offer discovery and the no-offer path. | US-12; FR-22 | DEV-01, DEV-03 | Done (functional slice) | The exact embedded catalogue remains authoritative and semantically matches fixture cases without trusting browser IDs. A fixture-only wrapper now supplies one deterministic selection-bound demonstration option per requested collection only after an exact miss and only for a valid fixture-mode selection; metadata and `no_data` outcome are server-derived. The explicit exact no-offer case remains empty, two options remain reviewable, invalid/live inputs fail closed, and no provider/network client is constructed. Checkout re-reads and rediscovers the option against the persisted visible selection. |
| DEV-05 | Implement simulated checkout, order creation, and exactly-once fulfilment initiation. | US-11, US-05; FR-03, FR-09, FR-20 | DEV-02A, DEV-04 | Done (functional slice) | The Domain model, trusted quote/outcome snapshot, and real-PostGIS confirmation service revalidate one visible fixture selection/currently discovered offer and persist one linked order/job. An authorised, antiforgery-protected Web GET re-reads the selection, rediscovers the option through the same exact-plus-demonstration service, and emits a requester-bound data-protected confirmation envelope. HTTP/PostGIS evidence retains safe no-offer/unowned paths, one queued order/job, sequential replay, and scoped order visibility; a controlled collision test proves database recovery returns the same one order/investigation. Formal browser cancellation/accessibility remains `DEV-10`; fulfilment/result presentation remains `DEV-06`. |
| DEV-06 | Implement fixture fulfilment, lifecycle persistence, provenance, and result review. | US-03, US-05, US-07; FR-04, FR-05, FR-08 to FR-10 | DEV-05 | Done (functional slice) | Typed embedded outcome resolution proves opaque `outcome-no-data`, one successful result, and all six supported normalised failure descriptors; the representative `failure-timeout` path reaches `Failed` with only a normalised category/code, no result, and repeat-delivery no-op behaviour. Successful provenance derives from the immutable selected-offer snapshot. Protected Buyer-own/Analyst-same-organisation result and preview routes render only safe context or return safe `404`; the order route still renders terminal `Failed`. The result page exposes neither opaque preview reference nor marker-set ID. Raw-provider payload redaction, retry policy, operator records, and live acquisition remain separate work. |
| DEV-07 | Implement clearly labelled simulated result markers in fixture/demo map results. | US-14; FR-24; QR-11, QR-15 | DEV-06 | Done (functional slice) | An embedded server-side GeoJSON catalogue validates deterministic simulated point markers and resolves them only when the persisted successful result has exact `fixture` source mode, result ID, and marker-set ID. The authorised result page emits only safe marker ID/latitude/longitude/label data for the read-only map; it visibly labels each as a simulated demo marker and never calls it a detected or dark vessel. Live, unknown, mismatched, queued, failed, and unauthorised results expose no markers. Ordinary HTTP and explicit PostGIS tests prove the contract; browser JavaScript execution and accessibility remain `DEV-10` work. |
| DEV-08 | Implement safe operator diagnostics, health/readiness, and correlated lifecycle evidence. | US-09; FR-14 to FR-16; QR-10 | DEV-06 | In progress | `DEV-08A` persists an opaque correlation ID and redacted lifecycle events with an operator-only detail route. `DEV-08B` adds a fail-closed controlled diagnostic boundary: raw synthetic payload/configuration text is dropped, only an allow-listed category/code/text can leave it, captured structured logging and real PostGIS/protected HTTP evidence prove the sentinel is absent, and unknown input falls back safely. `DEV-08C` adds a separate Worker executable, durable one-row heartbeat, and safe `/health/live` plus database-and-heartbeat `/health/ready` checks with fresh/missing/stale/unavailable local evidence. Deployment, migrations, provider readiness, multi-worker claiming, and QR-10 measurement evidence remain separate work. |
| DEV-09 | Implement the controlled live Copernicus adapter and opt-in live integration checks. | US-04; FR-06, FR-07, FR-15, FR-21; QR-03, QR-04 | DEV-06, DEV-08 | In progress | `DEV-09A` provides the bounded provider-neutral contract and fail-closed guard. `DEV-09B` provides no-value credential-presence checks, disabled-policy registration, and separate local User Secrets identifiers while fixture composition remains unchanged. `DEV-09C` maps typed no-data and closed failure outcomes through the safe lifecycle bridge. `DEV-09D` adds the unregistered fixed-endpoint OAuth/Sentinel-1 catalogue adapter and one authorised live catalogue check. `DEV-09E` adds the bounded IW/DV/HIGH 256×256 Process/archive/canonical-PNG store path and one temporary live-preview proof. `DEV-09F-A` reconciles fixture/live nullable fields and adds an unregistered persistence-only processor that derives the complete request from one linked tracked live order and persisted selection, rejects cross-wired selection/organisation/source/collection/date/AOI context before provider contact while preserving same-organisation Analyst purchase ownership, and persists only allow-listed live metadata copied from the immutable selected offer. `DEV-09F-B` adds the operational baseline plus nullable-field migrations and a separately invoked immutable-target-model adoption guard; `29` isolated tests use frozen historical DDL to prove new-schema migration, exact legacy adoption/data survival, live null persistence, idempotence, schema/index/constraint/table-persistence/RLS drift rejection, exact dedicated-port enforcement, successful fixture-only downgrade, and both unsafe-down guards. Confirmed customer-order forwarding, Worker/Web live composition, source-aware customer presentation, production upgrade/deployment, native download, and Sentinel-2 remain outstanding; fixture mode remains default and no startup path auto-migrates. |
| UX-02 | Implement the map-first shared Razor shell, compact accessible menu, responsive workflow panels, fixture/simulated status treatment, and safe map-unavailable fallback. | US-15; FR-25, FR-26; QR-01, QR-11, QR-17 | UX-01, DEV-02, DEV-07 | Done (implementation slice) | A shared Razor layout and responsive stylesheet now provide a public full-viewport world map, fixture badge, skip link, no-JavaScript navigation, and role-safe menu; existing map pages use layout sections and responsive map sizing. Local markup/authorisation and Node disclosure tests pass. At the UX-02 slice, Buyer and Analyst saw Home/New data request only and no order index was invented; the later scoped UX-03 slice now adds their role-safe orders links without adding generic checkout, operator-customer browsing, sign-out, or an account area. When the separate `DEV-02B` policy is enabled, Visitor sees Home/Create demo account/Sign in; Operator sees Home. Browser/visual/screen-reader/tile/hosted-CI evidence remains `DEV-10`/PR work. |
| UX-03 | Implement an ownership-filtered Buyer/Analyst orders index, then expose the corresponding role-safe navigation link. | US-00, US-15; FR-18, FR-25; QR-12, QR-14, QR-17 | UX-01, DEV-02, DEV-05 | Done (implementation slice) | The protected `/orders` route calls the existing server-side order boundary with the canonical session requester. Its projection contains only order ID/link, collection, fixture source mode, lifecycle state, and acquisition timestamp; Buyer-own, Analyst same-organisation, and Platform Operator empty-list rules are tested against PostGIS. Razor contract tests prove Buyer/Analyst headings, safe empty state, anonymous challenge, operator denial, and role-safe navigation; no owner, organisation, selection, confirmation, correlation, preview, generic checkout, bulk action, or operator customer browser is added. Browser/viewport/accessibility evidence remains `DEV-10`. |
| UX-04 | Refine the full-map selection composition, contextual candidate controls, direct fixture purchase routing, hierarchy back navigation, and post-confirmation order-index return. | US-01, US-11, US-15; FR-02, FR-03, FR-25, FR-26; QR-17 | UX-02, UX-03, DEV-03 to DEV-05 | Done (implementation slice) | The authorised new-selection route uses a full-viewport bounded map and retains the exact single-offer demo loader. It shows the 31-inclusive-day limit; missing, malformed, reversed, and over-limit request details keep the rail disabled while contextual `Purchase data` explains, highlights, and focuses the first problem. `Review purchase details` requires `Continue to purchase`. A valid unmatched single-collection fixture request now receives one selection-bound server-trusted demonstration option and goes directly to `/purchase`; two options or the explicit exact no-offer case retain Available data. The Purchase data notice and `Confirm purchase` create the existing order and redirect to `/orders`, with a fixed New data request Back parent. Client, Infrastructure, and Web contracts cover both 31/32-day boundaries, deterministic discovery, route choice, fallback, and no automatic order creation. Browser/assistive-technology evidence remains `DEV-10`. |
| DEV-10 | Complete the end-to-end P0 acceptance suite and collect bounded performance evidence. | All P0; QR-01, QR-07 to QR-10, QR-17 | DEV-02 to DEV-09, DEV-02B, UX-02 to UX-04 | Blocked | Every P0 criterion has passing evidence or an approved, documented gap; performance data is reproducible. The established CI workflow remains maintained through `CI-01`; browser, live, and deployment evidence stay separate until their artefacts exist. |
| DEV-11 | Prepare reproducible Hetzner deployment and verify the deployed MVP against a documented checklist. | All P0; QR-13 | DEV-10 | Blocked | Only after the fixture MVP is ready and the project owner is present: deployment, verification, shutdown/startup, and rollback/recovery evidence are documented. |

## Owner-approved quality infrastructure

| ID | Task | Specification trace | Depends on | Status | Definition of done |
| --- | --- | --- | --- | --- | --- |
| CI-01 | Add the early GitHub Actions verification gate for the implemented TDD layers. | QR-01 to QR-05, QR-07, QR-12, QR-14, QR-16 | TDD-04; owner approval | In progress | `ci.yml` runs on integration/release pull requests and pushes to `develop` or `main`; it restores the pinned SDK, verifies formatting, builds Release with warnings as errors, runs all existing default fixture tests and sequential disposable PostGIS categories, and retains safe test artifacts. The first hosted push/PR runs passed on 11 November 2026. Configure the observed CI and Sonar status checks as branch-protection requirements before marking the gate complete. A read-only GitHub check on 11 November found that the current private-repository plan requires GitHub Pro or a public repository to enable branch protection, so that remaining enforcement step is an owner account/repository decision; the manual delivery rule remains mandatory. Browser, live, deployment, and performance checks remain explicitly excluded until their artefacts exist. |
| SON-01 | Configure SonarQube Cloud analysis and quality gate. | QR-01, QR-03, QR-07, QR-16 | CI-01; owner-provided SonarQube Cloud project | Done | Repository `SONAR_TOKEN` secret and exact project/organisation variables enabled the trusted PR workflow; the scanner collects coverage from both default suites and the tagged disposable-PostGIS categories, then publishes `SonarCloud Code Analysis` as the quality-gate status. Its published status is ready to require together with CI when branch protection is configured. |

## Deliberate follow-up backlog

| ID | Task | Specification trace | Status |
| --- | --- | --- | --- |
| P1-01 | Add bounded retry and idempotent repeated-delivery handling. | US-06, FR-11, FR-12 | Parked |
| P1-02 | Add formal performance-comparison view/report. | US-08, FR-13 | Parked |
| P1-03 | Add temporary-file retention and cleanup automation. | US-10, FR-17 | Parked |
| P1-04 | Add persisted maritime-analyst operational review. | US-13, FR-23 | Parked |
| P2-01 | Consider curated fixture-AIS matching only if all P0/P1 work is complete and its labelling is unambiguous. | Feasibility boundary in specs | Parked |

## Definition of Ready

A task is **Ready** only when:

1. it links to one or more validated stories/requirements;
2. its dependencies are complete and its scope does not expand the specification;
3. its acceptance examples, including relevant negative cases, are written;
4. required fixtures, contracts, security constraints, and operational evidence are known; and
5. for implementation tasks, the approved technical plan explicitly supports it.

## Definition of Done

### Planning task

A planning task is done when its decision/artifact is documented, traceable to the specification, reviewed against scope, and approved where it creates a decision gate.

### Implementation task

An implementation task is done when:

1. its acceptance tests were specified before or alongside implementation and pass;
2. default tests use fixtures and make no live Copernicus calls;
3. relevant access-control, error, and no-data paths are tested;
4. secrets are not exposed in code, tests, logs, or UI;
5. fixture/simulated/live labels are accurate and simulated markers are never presented as detection;
6. traceability, operational evidence, and deployment verification are updated; and
7. the thesis evidence logbook/index is updated with factual results, limitations, and safe artefact links; and
8. the result has been reviewed for regressions and remains within the approved MVP scope.
