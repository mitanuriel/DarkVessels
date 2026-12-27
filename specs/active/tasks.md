# DarkVessels — Task Backlog

**Status:** Planning backlog\
**Purpose:** Track the work needed to turn the validated specification into a tested, deployable MVP.

**Related documents:** [validated product specification](specs.md) · [technical plan](plan.md) · [P0 traceability matrix](../../docs/testing/traceability.md) · [P0 acceptance-test catalogue](../verification/acceptance-catalogue.md) · [fixture contract](../verification/fixture-contract.md) · [test strategy](../../docs/testing/test-strategy.md)

## Working rules

1. This is a living execution backlog, not a second product specification.
2. No implementation task may begin before **Gate A — plan approval** is passed.
3. Each implementation slice follows TDD: specify the relevant acceptance tests first, make them pass in fixture mode, then add only the production behaviour required.
4. A task may not expand the validated scope without changing [specs.md](specs.md).
5. Each completed planning, quality, integration, CI/CD, deployment, performance, or incident task must update the [thesis evidence logbook](../../docs/thesis/logbook.md) and, where relevant, the [evidence index](../../docs/thesis/evidence-index.md).
6. CI/CD workflow YAML, deployment-specific Docker/Compose configuration, secret provisioning, and Hetzner work require an owner-present, explicitly approved session. On 11 November 2026, the owner approved the narrow early `CI-01` verification workflow; it is not deployment configuration and does not mark Phase 2 or `DEV-10` complete. The local `compose.test.yml` PostGIS harness remains a test-only profile.
7. Every task and vertical slice follows the mandatory [test-first delivery routine](../../docs/requirements/delivery-routine.md): readiness, feature branch from `develop`, red-green-refactor, relevant local proof, factual evidence, commit/push, feature PR to `develop`, passed CI/Sonar checks, then a separate verified release PR from `develop` to `main`.

## Identity security maintenance

`SEC-ID-01` (QR-16, QR-07) — Local verification passed for the Identity 10.0.16 patch. [Audit and regression evidence](../../docs/thesis/logbook.md#sec-id-01).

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
| DOC-02 | Group product and map UI specifications, acceptance and fixture rules, and HTTP contracts under `specs/`. Keep delivery, design and evidence in `docs/`. | DOC-01, UX-01, TDD-02/03, QA-API-01 | DOC-01 | Done | Preserve wording and IDs, resolve relative links and anchors, remove stale paths and verify the copied health contract with offline tests. [Local checks](../../docs/thesis/logbook.md#doc-02) passed on `eb36357` plus the moves, including 4/4 health cases. Hosted checks pending. |
| DOC-03 | Keep the existing specification, plan and tasks in `specs/active/`. Index significant new features in numbered `specs/changes/` folders with creation dates in the metadata. | DOC-02 | DOC-02 | Done | Preserve the existing documents and IDs. [Local verification](../../docs/thesis/logbook.md#doc-03) against `8fbe134` passed for links, DateRange pilot references, Release build and all four health cases. |
| DOC-04 | Adapt the [constitution](../constitution.md) to AI-assisted specification-driven development and TDD for maritime ordering. | QR-01, QR-03, QR-07, QR-11, QR-14, QR-16 | DOC-03 | Done | [Local review](../../docs/thesis/logbook.md#doc-04) verified 20 constitution links, AT-CHK-02 and AT-AUTH-03, numbering, fixture boundaries and release authority. |
| DOC-05 | Link the [repository map](../../docs/repository-map.md) from the agent guide and README. | Documentation navigation | DOC-04 | Done | [Local checks](../../docs/thesis/logbook.md#doc-05) verified the route links, identifiers and both entry points. |
| INF-00 | Initialise the DarkVessels source home with local Git, a classic .NET solution, repository hygiene, and project orientation. | Project foundation | DOC-01 | Done | `DarkVessels.sln`, `.gitignore`, and `README.md` exist; the local baseline is committed and contains no premature production application. |
| THS-01 | Establish the thesis evidence logbook and evidence index. | Revised assignment focus; all P0 | DOC-01 | Done | A factual logbook template and thesis-theme evidence map exist; no runtime result is invented. |
| THS-02 | Capture and index factual evidence continuously while the platform is planned, built, tested, deployed, and evaluated. | All | THS-01 | Ongoing | Every completed relevant task links to a logbook entry and supporting safe artefacts. |
| TDD-01 | Create a traceability matrix: user story → functional/quality requirement → acceptance scenario → implementation slice → evidence. | All P0; QR-01, QR-07 | DOC-01, THS-01 | Done | Every P0 story and functional requirement has a row and planned evidence. |
| TDD-02 | Turn every P0 acceptance criterion into a technology-neutral acceptance-test catalogue, including failure and access-denial cases. | US-00, US-01 to US-05, US-07, US-09, US-11, US-12, US-14 to US-16; QR-01, QR-12, QR-14, QR-15, QR-17 | TDD-01 | Done | Scenarios have stable IDs, clear inputs/outcomes, fixture/live classification, and no hidden implementation assumptions. |
| TDD-03 | Define versioned fixtures: users/roles, organisations, GeoJSON AOIs, dates, offers, previews, markers, statuses, and safe errors. | US-00 to US-05, US-07, US-11, US-12, US-14, US-16; QR-02 to QR-05 | TDD-02 | Done | The fixture contract supports the first end-to-end P0 slice without a network call. |
| TDD-04 | Define the test layers and source policy: domain, real PostGIS integration, browser, and opt-in live checks; document request/performance bounds. | All P0; QR-02 to QR-10 | TDD-02 | Done | Each scenario has a test layer and the live/fixture boundary, limits, and evidence strategy are documented. |
| TDD-05 | Decide whether Sentinel-2 remains after the conservative Sentinel-1 live path is working. | US-01, US-04, US-12 | TDD-04 | Done | A documented decision notes the impact on fixtures, live integration, and performance evidence. [Change 005](../changes/005-sentinel-2-preview/specs.md) approved. Follow the [delivery tasks](../changes/005-sentinel-2-preview/tasks.md). |

## Phase 1 — Technical planning and architecture

| ID | Task | Specification trace | Depends on | Status | Definition of done |
| --- | --- | --- | --- | --- | --- |
| ARC-01 | Select the lean .NET stack against testability, Hetzner deployment, learning value, and project time. | All P0; QR-02 to QR-04, QR-13 | DOC-01 | Approved | `.NET`, Razor Pages, Leaflet, Identity, EF Core/Npgsql/PostGIS, one Worker Service, fixture/live provider boundary, Docker Compose, and Hetzner are recorded in `plan.md`. |
| ARC-02 | Design the minimal domain model and ownership rules for user, organisation, role, selection, offer, order, investigation, result, provenance, and operational review. | US-00, US-01, US-05, US-07, US-11, US-13 | TDD-02 | Done | A model and ownership matrix support all P0 behaviours and no cross-organisation disclosure. |
| ARC-03 | Design the async lifecycle and provider boundaries, including `queued -> acquiring -> processing -> succeeded/no_data/failed`. | US-03, US-04, US-05, US-09; FR-04 to FR-06 | TDD-02 | Done | State transitions, terminal behaviour, errors, idempotency approach, and test seams are documented. |
| ARC-04 | Design the fixture contract, live-Copernicus adapter contract, provenance model, and result-storage policy. | US-03, US-04, US-07, US-12 | TDD-03, TDD-04 | Done | Contracts define success, no-data, invalid request, auth/configuration error, rate limit, timeout, and malformed response. |
| ARC-05 | Design authentication, organisation isolation, role permissions, configuration, secret handling, and log redaction. | US-00, US-04, US-09, US-11; FR-15, FR-18, FR-23 | TDD-02 | Done | Permissions and sensitive-data rules are testable and documented. |
| ARC-06 | Design map/AOI validation, offer selection, simulated checkout, and result-map flows. | US-01, US-02, US-07, US-11, US-12, US-14 | TDD-02, ARC-02 | Done | Screen/endpoint flow identifies validations, errors, and needed fields without adding scope. |
| UX-01 | Specify the map-first application shell, accessible role-aware navigation, responsive workflow panels, and no-network map fallback. | US-15; FR-25, FR-26; QR-17 | ARC-05, ARC-06 | Done | [Map-first web experience](map-first-web-experience.md), product requirements, traceability, acceptance scenarios, and planning evidence define the visual direction and safety boundaries without claiming UI/browser implementation. |
| ARC-07 | Design observability, health/readiness, performance measurements, deployment topology, and Hetzner verification procedure. | US-09; QR-09, QR-10, QR-13 | TDD-04 | Done | Metrics/events, checks, configuration, deployment steps, and verification evidence are defined. |

## Gate A — Plan approval

Implementation begins only after these are approved:

1. minimal .NET architecture;
2. request bounds and conservative Sentinel collection scope;
3. test-first strategy and fixture/live separation;
4. security and organisation-boundary design; and
5. deployment and operational-evidence plan.

Gate A was approved by the project owner on 2 November 2026. The approval record is in [Gate A review](../../docs/architecture/gate-a-review.md).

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
| DEV-02C | Add consent-based login continuity and prove database-backed account/order reuse. | US-00, US-16; FR-18, FR-27, FR-28; QR-12, QR-14 | DEV-02B, DEV-05, DEV-11A | Done (local implementation slice) | Login and fixture registration expose `Keep me signed in on this device`; opting in produces a bounded 30-day sliding HttpOnly SameSite=Lax authentication cookie, while the unchecked path remains session-only. Authenticated navigation provides a POST/antiforgery sign-out action. Focused Web tests prove both cookie forms, safe logout, and later re-login to the stored account; a dedicated disposable PostGIS test proves a newly authenticated client sees the order persisted by an earlier checkout session. Compose retains operational/Identity PostgreSQL data and Data Protection keys in named volumes. Passwords remain Identity hashes, never application-managed plaintext. Production Identity migrations, encrypted keys, recovery/lockout, browser acceptance, backup/restore, and deployment remain separate work. |
| DEV-03 | Implement map-based AOI/date/collection selection and configured-bounds validation. | US-01, US-02; FR-01, FR-02, FR-19 | DEV-02A | Done (functional slice) | Typed date/AOI/collection validation, the Leaflet click-to-GeoJSON input map, durable creation service, and a read-only AOI review-map contract are implemented. A valid form submission passes only trusted identity plus typed values to the service; it derives ownership, snapshots the fixture-only server source policy, checks topology/geographic area through PostGIS, then writes one SRID-4326 selection and redirects to review. A fresh local PostGIS run proves the durable valid-create path (including trusted ownership, `text[]` collections, and fixture source mode), safe no-write paths for self-intersecting and over-area AOIs, and persisted Buyer/Analyst review-map/`404` access routes. The input map retains a labelled keyboard-operable GeoJSON alternative with linked instructions/status; unavailable pointer controls start disabled. The review map is generated only after the same server-side visible-selection lookup and serializes a narrow numeric GeoJSON Polygon; it has no edit/data endpoint. The approved Phase 3/`DEV-10` browser suite remains required for the complete sign-in-to-result journey and accessibility evaluation; its absence is not represented as a passing browser result. |
| DEV-04 | Implement deterministic offer discovery and the no-offer path. | US-12; FR-22 | DEV-01, DEV-03 | Done (functional slice) | The exact embedded catalogue remains authoritative and semantically matches fixture cases without trusting browser IDs. A fixture-only wrapper now supplies one deterministic selection-bound demonstration option per requested collection only after an exact miss and only for a valid fixture-mode selection; metadata and `no_data` outcome are server-derived. The explicit exact no-offer case remains empty, two options remain reviewable, invalid/live inputs fail closed, and no provider/network client is constructed. Checkout re-reads and rediscovers the option against the persisted visible selection. |
| DEV-05 | Implement simulated checkout, order creation, and exactly-once fulfilment initiation. | US-11, US-05; FR-03, FR-09, FR-20 | DEV-02A, DEV-04 | Done (functional slice) | The Domain model, trusted quote/outcome snapshot, and real-PostGIS confirmation service revalidate one visible fixture selection/currently discovered offer and persist one linked order/job. An authorised, antiforgery-protected Web GET re-reads the selection, rediscovers the option through the same exact-plus-demonstration service, and emits a requester-bound data-protected confirmation envelope. HTTP/PostGIS evidence retains safe no-offer/unowned paths, one queued order/job, sequential replay, and scoped order visibility; a controlled collision test proves database recovery returns the same one order/investigation. Formal browser cancellation/accessibility remains `DEV-10`; fulfilment/result presentation remains `DEV-06`. |
| DEV-06 | Implement fixture fulfilment, lifecycle persistence, provenance, and result review. | US-03, US-05, US-07; FR-04, FR-05, FR-08 to FR-10 | DEV-05 | Done (functional slice) | Typed embedded outcome resolution proves opaque `outcome-no-data`, one successful result, and all six supported normalised failure descriptors; the representative `failure-timeout` path reaches `Failed` with only a normalised category/code, no result, and repeat-delivery no-op behaviour. Successful provenance derives from the immutable selected-offer snapshot. Protected Buyer-own/Analyst-same-organisation result and preview routes render only safe context or return safe `404`; the order route still renders terminal `Failed`. The result page exposes neither opaque preview reference nor marker-set ID. Raw-provider payload redaction, retry policy, operator records, and live acquisition remain separate work. |
| DEV-07 | Implement clearly labelled simulated result markers in fixture/demo map results. | US-14; FR-24; QR-11, QR-15 | DEV-06 | Done (functional slice) | An embedded server-side GeoJSON catalogue validates deterministic simulated point markers and resolves them only when the persisted successful result has exact `fixture` source mode, result ID, and marker-set ID. The authorised result page emits only safe marker ID/latitude/longitude/label data for the read-only map; it visibly labels each as a simulated demo marker and never calls it a detected or dark vessel. Live, unknown, mismatched, queued, failed, and unauthorised results expose no markers. Ordinary HTTP and explicit PostGIS tests prove the contract; browser JavaScript execution and accessibility remain `DEV-10` work. |
| DEV-08 | Implement safe operator diagnostics, health/readiness, and correlated lifecycle evidence. | US-09; FR-14 to FR-16; QR-10 | DEV-06 | Done (bounded P0 operations slice) | `DEV-08A` persists an opaque correlation ID and redacted lifecycle events with an operator-only detail route. `DEV-08B` adds a fail-closed controlled diagnostic boundary: raw synthetic payload/configuration text is dropped, only an allow-listed category/code/text can leave it, captured structured logging and real PostGIS/protected HTTP evidence prove the sentinel is absent, and unknown input falls back safely. `DEV-08C` adds a separate Worker executable, durable one-row heartbeat, and safe `/health/live` plus database-and-heartbeat `/health/ready` checks with fresh/missing/stale/unavailable local evidence. `DEV-08D` retains measured live queue age, provider duration where observed, source/state, and durable retry evidence while missing history and fixture timing remain `Unavailable`; guarded migrations prevent silent loss. All four `AT-OPS-01..04` scenarios have local and hosted evidence. Provider-specific readiness, multi-worker composition, deployment, and telemetry sinks remain separate work and are not claimed by this completed bounded slice. |
| DEV-09 | Implement the controlled live Copernicus adapter and opt-in live integration checks. | US-04; FR-06, FR-07, FR-15, FR-21; QR-03, QR-04 | DEV-06, DEV-08 | In progress | `DEV-09A` provides the bounded provider-neutral contract and fail-closed guard. `DEV-09B` provides no-value credential-presence checks, disabled-policy registration, and separate local User Secrets identifiers while fixture composition remains unchanged. `DEV-09C` maps typed no-data and closed failure outcomes through the safe lifecycle bridge. `DEV-09D` adds the unregistered fixed-endpoint OAuth/Sentinel-1 catalogue adapter and one authorised live catalogue check. `DEV-09E` adds the bounded IW/DV/HIGH 256×256 Process/archive/canonical-PNG store path and one temporary live-preview proof. `DEV-09F-A` reconciles fixture/live nullable fields and adds an unregistered persistence-only processor that derives the complete request from one linked tracked live order and persisted selection, rejects cross-wired selection/organisation/source/collection/date/AOI context before provider contact while preserving same-organisation Analyst purchase ownership, and persists only allow-listed live metadata copied from the immutable selected offer. `DEV-09F-B` adds the operational baseline plus nullable-field migrations and a separately invoked immutable-target-model adoption guard; `29` isolated tests use frozen historical DDL to prove new-schema migration, exact legacy adoption/data survival, live null persistence, idempotence, schema/index/constraint/table-persistence/RLS drift rejection, exact dedicated-port enforcement, successful fixture-only downgrade, and both unsafe-down guards. `DEV-09F-C` adds an unregistered confirmed-live-order transaction: a short `FOR UPDATE SKIP LOCKED` claim persists `Acquiring` before a fresh context reloads the linked order/selection and applies one controlled provider outcome. `DEV-09F-D` makes the protected result route source-aware for an already persisted live result: Buyer-own and same-organisation Analyst can see safe live provenance, timing, fixed non-detection scope, and no fixture markers; the fixture-only preview provider returns a safe `404` and no opaque result/reference value reaches HTML. `DEV-09F-E` compensates only a stored opaque preview orphaned by a terminal persistence fault, with exact-reference validation, symlink refusal, no replay, and no masking of the database error; it deliberately retains previews after a successful save. `P1-03` separately cleans only exact stale private staging files with a path-free audit and no result mutation. Changes [002](../changes/002-live-preview-checkout/tasks.md) and [005](../changes/005-sentinel-2-preview/tasks.md) subsequently connected live orders and protected radar and optical PNGs. Fixture remains the default. The optical trial used separate local processes. Hosted live operation was outside scope. Final-preview expiry and poison-work quarantine remain open. Native product downloads are outside scope. |
| UX-02 | Implement the map-first shared Razor shell, compact accessible menu, responsive workflow panels, fixture/simulated status treatment, and safe map-unavailable fallback. | US-15; FR-25, FR-26; QR-01, QR-11, QR-17 | UX-01, DEV-02, DEV-07 | Done (implementation slice) | A shared Razor layout and responsive stylesheet now provide a public full-viewport world map, fixture badge, skip link, no-JavaScript navigation, and role-safe menu; existing map pages use layout sections and responsive map sizing. Local markup/authorisation and Node disclosure tests pass. The later scoped UX-03 slice adds role-safe order links, and `DEV-02C` adds a generic signed-in indicator plus POST-only sign-out without exposing owner or organisation values. When fixture registration is enabled, Visitor sees Home/Create demo account/Sign in; Operator sees Home plus signed-in/sign-out state only. Browser/visual/screen-reader/tile/hosted-CI evidence remains `DEV-10`/PR work. |
| UX-03 | Implement an ownership-filtered Buyer/Analyst orders index, then expose the corresponding role-safe navigation link. | US-00, US-15; FR-18, FR-25; QR-12, QR-14, QR-17 | UX-01, DEV-02, DEV-05 | Done (implementation slice) | The protected `/orders` route calls the existing server-side order boundary with the canonical session requester. Its projection contains only order ID/link, collection, fixture source mode, lifecycle state, and acquisition timestamp; Buyer-own, Analyst same-organisation, and Platform Operator empty-list rules are tested against PostGIS. Razor contract tests prove Buyer/Analyst headings, safe empty state, anonymous challenge, operator denial, and role-safe navigation; no owner, organisation, selection, confirmation, correlation, preview, generic checkout, bulk action, or operator customer browser is added. Browser/viewport/accessibility evidence remains `DEV-10`. |
| UX-04 | Refine the full-map selection composition, contextual candidate controls, direct fixture purchase routing, hierarchy back navigation, and post-confirmation order-index return. | US-01, US-11, US-15; FR-02, FR-03, FR-25, FR-26; QR-17 | UX-02, UX-03, DEV-03 to DEV-05 | Done (implementation slice) | The authorised new-selection route uses a full-viewport bounded map and retains the exact single-offer demo loader. It shows the 31-inclusive-day limit; missing, malformed, reversed, and over-limit request details keep the rail disabled while contextual `Purchase data` explains, highlights, and focuses the first problem. `Review purchase details` requires `Continue to purchase`. A valid unmatched single-collection fixture request now receives one selection-bound server-trusted demonstration option and goes directly to `/purchase`; two options or the explicit exact no-offer case retain Available data. The Purchase data notice and `Confirm purchase` create the existing order and redirect to `/orders`, with a fixed New data request Back parent. Client, Infrastructure, and Web contracts cover both 31/32-day boundaries, deterministic discovery, route choice, fallback, and no automatic order creation. Browser/assistive-technology evidence remains `DEV-10`. |
| DEV-10 | Complete the end-to-end P0 acceptance suite and collect bounded performance evidence. | All P0; QR-01, QR-07 to QR-10, QR-17 | DEV-02 to DEV-09, DEV-02B, UX-02 to UX-04 | Blocked | Every P0 criterion has passing evidence or an approved, documented gap; performance data is reproducible. The established CI workflow remains maintained through `CI-01`; browser, live, and deployment evidence stay separate until their artefacts exist. |
| DEV-11 | Prepare reproducible Hetzner deployment and verify the deployed MVP against a documented checklist. | All P0; QR-13 | DEV-10 | In progress (private fixture deployment verified) | `DEV-11A` now supplies separate lightweight Web, Worker, PostGIS, and one-shot Migrator containers plus a local start/migrate/health/restart runbook. The fresh isolated smoke passed liveness/readiness, distinct-service, Web-only restart, repeat-migration, image-size, non-root, and runtime-only checks. PR `#39` revision `b912426` passed the same independent disposable container gate together with Verify, Sonar analysis, and the published quality gate. [Change 007](../changes/007-deployment/tasks.md) records private publication and automatic Hetzner upgrades through main `6a7400a`. Public DNS/TLS, full archive restoration and cross-version rollback remain unverified. [19 December review](../../docs/deployment/readiness.md) records the draft Identity baseline, passing local model and repeat-migration checks, PostgreSQL version limits and remaining deployment gates. |

## Owner-approved quality infrastructure

| ID | Task | Specification trace | Depends on | Status | Definition of done |
| --- | --- | --- | --- | --- | --- |
| CI-01 | Add the early GitHub Actions verification gate for the implemented TDD layers. | QR-01 to QR-05, QR-07, QR-12, QR-14, QR-16 | TDD-04; owner approval | In progress | `ci.yml` runs on integration/release pull requests, pushes to `main` and manual dispatches. The [local trigger matrix](../../docs/thesis/logbook.md#ci-01-push-filters) passed with Sonar branch analysis retained on `develop`. CI restores the pinned SDK, verifies formatting, builds Release with warnings as errors, runs all existing default fixture tests and sequential disposable PostGIS categories, and retains safe test artifacts. It now also has an independent `Containerize` job that resolves Compose, builds separated images, enforces size/non-root/no-SDK gates, applies migrations explicitly to fresh PostGIS, starts Web/Worker, verifies liveness/readiness and separate containers, then removes the disposable volumes. PR `#39` revision `b912426` passed Verify, Containerize, Sonar analysis, and the published quality gate. Configure the observed CI and Sonar status checks as branch-protection requirements before marking the gate complete. A read-only GitHub check found that the current private-repository plan requires GitHub Pro or a public repository to enable branch protection, so the remaining enforcement step is an owner account/repository decision; the manual delivery rule remains mandatory. The full browser journey, live calls and benchmarks remain outside CI. Publication and private deployment run separately through main CD. Hadolint 2.16.1 passed locally with five informational findings and rejected a temporary final root user at warning level. See [the lint evidence](../../docs/thesis/logbook.md#ci-01-dockerfile-lint) for commands and limits. |
| CI-01A | Detect unnecessary C# assignments with the SDK. | QR-16 | CI-01 | Verified locally ([evidence](../../docs/thesis/logbook.md#ci-01a-unused-assignments)), hosted checks pending | The existing formatter rejects a temporary overwritten assignment with IDE0059. Clean formatting, Release build and default fixture suites pass without bulk edits or suppressions. |
| SON-01 | Configure SonarQube Cloud analysis and quality gate. | QR-01, QR-03, QR-07, QR-16 | CI-01; owner-provided SonarQube Cloud project | Done | Repository `SONAR_TOKEN` secret and exact project/organisation variables enabled the trusted PR workflow; the scanner collects coverage from both default suites and the tagged disposable-PostGIS categories, then publishes `SonarCloud Code Analysis` as the quality-gate status. Its published status is ready to require together with CI when branch protection is configured. |

## Architecture and QA review

| ID | Task | Specification trace | Depends on | Status | Definition of done |
| --- | --- | --- | --- | --- | --- |
| QA-ARCH-01 | Document the as-is application dependency graph. | QR-07; architecture evidence | Integrated application baseline | Done | Label the baseline; reconcile every direct .NET project reference and distinguish runtime service relationships from build edges. |
| QA-API-01 | Describe and verify the existing operational HTTP contract. | US-09; FR-16; QR-07; AT-OPS-03 | DEV-08C | Done | A checked-in contract describes only the two anonymous health probes; tests compare liveness 200 and readiness 200/503 status, JSON shape, and safe vocabulary. No runtime change or live calls. |
| QA-CDSE-01 | Document the bounded outbound Copernicus HTTP contract separately. | US-04; FR-21; QR-07 | DEV-09D; DEV-09E | Done | The client projection matches the three existing adapter operations, documents source and local bounds, and is verified offline without enabling provider use. |
| QA-AGENT-01 | Document repository instructions for AI contributors. | Process only, QR-07 and QR-16 | Test-first delivery routine | Done | Root `AGENTS.md` preserves spec-first TDD and evidence requirements. Agents may merge verified feature PRs into `develop`. Only the repository owner may open and merge release PRs into `main`. See [local review](../../docs/thesis/logbook.md#log-2026-12-17-02). |
| QA-MUT-01 | [Evaluate DateRange test sensitivity](#qa-mut-01). | FR-02, QR-01, QR-03, QR-07 | Existing Domain tests | Done (local diagnostic) | Verify file scope in reports and review survivors against the inclusive date rules. |

## Deliberate follow-up backlog

| ID | Task | Specification trace | Status |
| --- | --- | --- | --- |
| P1-01 | Add bounded retry and idempotent repeated-delivery handling. | US-06, FR-11, FR-12 | Done (bounded live-worker seam) — an injected policy permits at most two retries, after 30 seconds and then 60 seconds, only for `ProviderUnavailable`, `RequestTimedOut`, and `RateLimited`. It durably records the safe classified retry, count, and due UTC instant; the exact live claim query cannot take it early. Rejected, authentication/configuration, and malformed-response failures remain terminal. The live Worker now registers the transaction and retry policy. The local acquisition demonstrations did not exercise live retry recovery. |
| P1-02 | Add formal performance-comparison view/report. | US-08, FR-13 | Done (bounded evidence slice) — terminal fixture and live-seam flows persist one explicit nullable evidence row; `/performance` applies Buyer-own/Analyst-same-organisation visibility and shows source, selection/AOI/date/collection context, captured live acquisition/bytes/lifecycle/bounds, and `Unavailable` for uncollected catalogue/product/processing fields. These controlled measurements do not establish a customer benchmark. |
| P1-03 | Add temporary-file retention and cleanup automation. | US-10, FR-17 | Done (unregistered staging-retention seam) — an injected 24-hour policy with an hourly recurring worker sweeps only exact stale private `.preview-{guid}.tmp` staging files. Published opaque `.png` previews and result metadata remain retained. Every sweep writes a path-free completed/failed audit; cleanup I/O/access failure cannot alter a successful investigation. This task did not register a staging cleanup scheduler. Live preview storage is a separate checkout responsibility. |
| P1-04 | Add persisted maritime-analyst operational review. | US-13, FR-23 | Done — a terminal order accepts one immutable `Usable` or `Requires follow-up` record only from a same-organisation Maritime Analyst. Reviewer, UTC timestamp, and status are persisted separately from the acquisition result; authorised users see the labelled operational-usability status, while only analysts can enter it. |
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

## QA-MUT-01

**Diagnostic run complete with a generation limitation.** [Criteria and reproduction](../../docs/testing/test-strategy.md#qa-mut-01) · [Plan](plan.md#qa-mut-01) · [Results and skipped checks](../../docs/thesis/logbook.md#qa-mut-01). On base `99664cc`, `python3 scripts/date-range-mutation.py` passed 99 then 100 tests. The new single-day assertion caught one survivor (17 then 18 killed of 20 tested). Only DateRange had reported mutants. Stryker generated project-wide candidates before filtering. Formatting and Release build passed for Domain.Tests.

Integration verification on `210fd99` (base `eb36357`) repeated the post-test pilot in 24.0 seconds with 18/20 killed. Audited restore, formatting, strict Release build and 518 default tests passed. See the [commands and scope limits](../../docs/thesis/logbook.md#integration-verification-on-develop-base-eb36357).

[PR #63](https://github.com/mitanuriel/DarkVessels/pull/63) follow-up at `55f2745`: 10 offline Python tests passed. The Sonar workflow now collects Python coverage. A separate local pilot reproduced 18/20 in 17.4 seconds. [Evidence](../../docs/thesis/logbook.md#python-runner-coverage)

## SON-02 · Web reliability and focused cleanup (17 December 2026)

- Specification checkpoint (US-01, AT-SEL-01, US-09, AT-OPS-03, QR-16). Keep the review polygon exactly closed in X and Y, reject malformed stored geometry safely, and preserve host lifetime, anonymous probes and fixture startup. No product, storage, access or HTTP contract changes.
- Plan. Compare the main inventory with develop. Characterise one-step endpoint mismatches and differing altitude before using exact two-dimensional coordinate equality. Await the host. Limit cleanup to Web code with existing fixture checks. Keep provider, schema, policy and unrelated test-suite changes separate.
- Tasks. Run focused serializer and host tests before and after refactoring, then check parser, fixture users, client assertions, audit, format, strict build and default suites. Record local results and remaining hosted checks.
- Local checks passed on develop base ada9060 with the [recorded commands and limits](../../docs/thesis/logbook.md#son-02), including 15 focused and 521 default tests. See [inventory and deferrals](../../docs/testing/sonar-triage.md). PR verification pending at handoff to CI. No main closure claimed.

## UX-05 · Verify five map accessibility findings (17 December 2026)

From develop 900477e, trace US-15 and US-14 to FR-24..26, QR-17, AT-UX-01, AT-UX-03 and AT-MAP-02. Check named regions, status feedback, both read-only maps and marker keyboard operation. Exercise missing scripts, blocked tiles, fallback instructions and existing visibility guards. Run affected tests first, then client, format, strict build and default suites. Record browser scope and limitations separately from assistive technology testing.
- AT-UX-04 follow-up. At 390 × 844 the header intercepted the alternative input summary and the request panel covered attribution. At desktop width the summary covered zoom. Separate these control areas and verify keyboard and pointer targets on the same fixtures.
- Verified locally at 23ba252. All 23 focused and 521 default tests passed, along with client, audit, strict build, formatting and bounded Chrome checks. See [evidence and limits](../../docs/thesis/logbook.md#ux-05). Hosted checks remain with the PR. Full assistive-technology validation remains open.

## SEC-SCA-01 — dependency verification (QR-16, QR-07)

Require the existing PR restore to audit every project including transitives. Verify direct and transitive failures, incomplete project evidence, unavailable feeds and a clean run offline. On Mondays and manual dispatch, recheck both integration and release branches with current advisory data, including npm development dependencies at high severity and above. Keep fixes reviewed and exclude deployment and image scanning.

Local evidence passed for the [audit policy](../../docs/testing/ci-pipeline.md#sec-sca-01) and [fixture suite](../../docs/thesis/logbook.md#sec-sca-01). Scheduled execution awaits release to main.

## SEC-PG-01 — PostgreSQL provider alignment (QR-16, QR-07)

Resolve NU1605 in PR #81. Keep Npgsql, its EF provider and the spatial extension at 10.0.4 with the EF Core 10.0.16 changes from #80. Verify restore, build, migration snapshot and fixture tests. [Local evidence](../../docs/thesis/logbook.md#sec-pg-01) passed. Verify hosted PostGIS, container, dynamic analysis and Sonar checks before merge.

## SEC-SCA-02 — Dependabot version updates (QR-16, QR-07)

Check NuGet projects, npm and GitHub Actions on develop every Monday at 09:00 Europe/Copenhagen. Group related updates, exclude semantic major upgrades and allow two open version PRs per ecosystem. Verify configuration and manifest coverage locally. After release to main, confirm the first bot PR targets develop and passes normal checks before merging. Keep automatic fixes and automatic merging off.

Local checks passed. See [policy](../../docs/testing/ci-pipeline.md#sec-sca-02) and [evidence](../../docs/thesis/logbook.md#sec-sca-02). Bot execution and Sonar credentials remain open.

## SEC-SCA-03 — JavaScript coverage dependency maintenance (QR-16, QR-07)

Address Dependabot alert #4 in the development-only c8 dependency tree. Require a clean npm install with lifecycle scripts disabled, a clean audit including development dependencies, and identical LCOV records for the six client scripts before and after the change on the same Node version. Preserve the client tests, coverage commands and workflow gates. Verify hosted Sonar analysis and the quality gate on the PR head.

Local checks passed on Node 20.20.2. See [SEC-SCA-03 evidence](../../docs/thesis/logbook.md#sec-sca-03) and [override removal criteria](../../docs/testing/ci-pipeline.md#sec-sca-03). Track hosted checks on the maintenance PR. Recheck alert #4 after release to main.

## Change 002 — Live preview checkout

Approved 18 December 2026. Follow the [change tasks](../changes/002-live-preview-checkout/tasks.md) for US-04/05/07/11/12. The order detail replaces the post-confirmation index redirect. Prior evidence describes the earlier release.

## [Two-click selection](../changes/003-rectangle-selection/specs.md)

Track US-01 AC5 and US-15 AC7–8 in [RECT-01..03](../changes/003-rectangle-selection/tasks.md), verified against AT-RECT-01..03.

## Saved scene viewer

See [change 004](../changes/004-scene-viewer/tasks.md) for US-07 AC5. See [change 006](../changes/006-scene-viewer-controls/tasks.md) for dragging, resize and reset.

## Copernicus coordinate boundary verification

US-04 · FR-08 · AT-LIVE-01. Verified locally on 19 December 2026. Preserve the [five-area measurements](../../docs/thesis/aarhus-aoi.md) and check 512 and 513 positions through catalogue and Process requests. All 569 offline tests passed and the focused tests detected four temporary boundary errors. See the [verification record](../../docs/thesis/logbook.md#copernicus-coordinate-boundaries).

## Documentation review · 27 December 2026

Reconcile DEV-09/10/11, US-04/07, QR-13/16 and changes 002/005/007 against develop `26b698f`. Check the README and repository map through to code, scenarios, recorded runs and remaining limits. Verify local links and fragments, current evidence references and whitespace. Record outcomes in the [logbook](../../docs/thesis/logbook.md#verification-record-review). No behaviour change.

Pass · The local documentation check moved from six missing references and two invalid targets to 883 valid local links, including 54 repository map links. Code routes, change IDs, append-only logbook history and `git diff --check` passed. No local runtime tests or operational checks were repeated.
