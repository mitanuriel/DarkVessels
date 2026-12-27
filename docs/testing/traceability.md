# DarkVessels — P0 Traceability Matrix

**Status:** Partial P0 verification. Dated results describe their original test environments. See changes 002 and 005 for subsequent live checkout evidence.\
**Purpose:** Connect each P0 requirement to a named acceptance scenario, implementation slice, and thesis evidence.

**Related documents:** [product specification](../../specs/active/specs.md) · [technical plan](../../specs/active/plan.md) · [task backlog](../../specs/active/tasks.md) · [acceptance-test catalogue](../../specs/verification/acceptance-catalogue.md)

## Reading this matrix

- `AT-*` identifies a stable acceptance scenario in the catalogue. It does not mean the test exists or passes yet.
- Default scenarios use deterministic fixtures only. Provider-contract tests use a controlled fake; live checks are opt-in.
- Future evidence for an automated scenario is: implementation commit, test result/CI run, relevant safe artefact, and factual logbook entry.
- P1 requirements are deliberately not hidden inside P0 completion criteria.

## P0 story route

| P0 story | Functional requirements | Quality requirements | Scenario IDs | Planned layers | Slice | Planned evidence |
| --- | --- | --- | --- | --- | --- | --- |
| `US-00` Access and roles | `FR-18`, P0 role portion of `FR-23`, `FR-28` | `QR-01`, `QR-07`, `QR-12`, `QR-14` | `AT-AUTH-01..05`, `AT-ORD-01` | Web/cookie and authorisation integration; browser remains `DEV-10` | `DEV-02`, `DEV-02C`, `UX-03` | Seeded/stored users, session/persistent-cookie and sign-out assertions, denial assertions, reauthenticated scoped order-list evidence, CI result |
| `US-16` Fixture-demo registration | `FR-27`, `FR-28` | `QR-01`, `QR-03`, `QR-12`, `QR-14` | `AT-REG-01..02`, `AT-AUTH-05` | Fixture Web integration; browser route remains `DEV-10` | `DEV-02B`, `DEV-02C` | Disabled-policy, antiforgery, Buyer-only/private-organisation, explicit session choice, later reauthentication, and safe-failure assertions |
| `US-15` Map-first navigation | `FR-25`, `FR-26` | `QR-01`, `QR-07`, `QR-12`, `QR-14`, `QR-17` | `AT-UX-01..05`, `AT-ORD-01` | Implemented markup/client contract and authorisation integration; fixture browser pending | `UX-02`, `UX-03`, `UX-04` done; `DEV-10` | Shared shell, exact demo prefill, 31-day/reversed/missing-field guidance, purchase-detail review, fixed hierarchy return, scoped order index, POST-only sign-out, and role-safe-menu contract evidence; controlled viewport/browser evidence pending |
| `US-01` Map selection | `FR-01`, `FR-02`, `FR-19` | `QR-01`, `QR-02`, `QR-03`, `QR-05` | `AT-SEL-01..03` | Browser, validation domain, PostGIS | `DEV-03` | GeoJSON fixture, validation result, map evidence |
| `US-02` Bounded request | `FR-02`, `FR-07`, `FR-08` | `QR-01`, `QR-02`, `QR-03`, `QR-08`, `QR-09` | `AT-SEL-03..05`, `AT-OFFER-04`, `AT-CTL-01` | Domain, provider contract, worker, live opt-in | `DEV-03`, `DEV-09` | Effective-bounds record, captured request |
| `US-12` Offers | `FR-02`, `FR-07`, `FR-22` | `QR-01`, `QR-03..05`, `QR-08` | `AT-OFFER-01..04` | Fixture/provider contract, browser | `DEV-04`, `DEV-09` | Exact fixture catalogue plus deterministic selection-bound demonstration-option contract; bounded live-query assertion remains gated |
| `US-11` Mock purchase | `FR-02..04`, `FR-09`, `FR-20`, `FR-22` | `QR-01`, `QR-03`, `QR-12` | `AT-SEL-01`, `AT-OFFER-03`, `AT-CHK-01..03`, `AT-LIFE-02` | Browser, domain, persistence/worker | `DEV-04`, `DEV-05`, `UX-04` | Valid arbitrary one-collection fixture request and exact one-offer request redirect to `/purchase`; multiple/explicit no-offer fallback, purchase notice/confirmation, order/job count, and protected order-index redirect |
| `US-03` Fixture run | `FR-05`, `FR-10` | `QR-01..05`, `QR-11` | `AT-FIX-01..02`, `AT-POL-01` | Fixture component, worker, browser label | `DEV-01`, `DEV-06` | Fixture manifest, no-network guard |
| `US-04` Live acquisition | `FR-04`, `FR-06..08`, failure-classification portion of `FR-11`, `FR-15`, `FR-21` | `QR-03`, `QR-04`, `QR-06`, `QR-08..10` | `AT-LIVE-01..05`, `AT-CFG-01`, `AT-CTL-01` | Provider-neutral contract, controlled HTTP/storage adapter, persistence-only lifecycle seam, operational migration/adoption seam, confirmed-order Worker transaction, source-aware protected result route, separate catalogue/preview live opt-ins | `DEV-09` | Focused provider/process/storage suite passed `97`; the first live checks covered catalogue and preview only. `DEV-09F-A` adds synthetic-provider order/selection linkage, typed lifecycle application, safe live-result metadata, and a disposable-PostGIS round trip. `DEV-09F-B` adds the two-step operational migration chain plus guarded exact-baseline adoption; `29` isolated tests use frozen historical DDL, preserve fixture rows, accept live nulls, reject schema/index/constraint/table-persistence/RLS drift, require the dedicated migration target, prove the safe fixture-only downgrade, and block both unsafe down-migration paths. The explicit Migrator switch provides the reviewed planned-downtime adoption procedure without Web/Worker startup registration. `DEV-09F-C` adds a `FOR UPDATE SKIP LOCKED` claim, fresh persisted rehydration, terminal persistence, and five sequential controlled-provider/PostGIS proofs including concurrent-call exclusion and no automatic replay after an untyped exception. `DEV-09F-D` adds Buyer-own/Analyst-same-organisation safe presentation for a persisted synthetic live result without opaque identifier/reference leakage, fixture markers, or live-store composition. A separate P1-03 seam cleans only stale private staging files; changes 002 and 005 subsequently connected checkout and preview delivery. Poison-work quarantine remains open. |
| `US-05` Progress | `FR-04`, `FR-09` | `QR-01`, `QR-02`, `QR-10`, `QR-12`, `QR-14` | `AT-LIFE-01..03` | State-machine domain, integration, browser | `DEV-05`, `DEV-06` | Transition history, safe not-found result |
| `US-07` Result review | `FR-08..10`, `FR-19`, `FR-21` | `QR-01`, `QR-03`, `QR-11` | `AT-RES-01..02` | Result integration, browser | `DEV-06`, `DEV-07` | Result/provenance and UI assertions |
| `US-14` Simulated markers | `FR-24` | `QR-01`, `QR-11`, `QR-15` | `AT-MAP-01..03` | Map contract, fixture browser | `DEV-07` | Marker coordinate/label evidence |
| `US-09` Operations | `FR-14`, `FR-15`, `FR-16` | `QR-01`, `QR-06`, `QR-10`, `QR-14` | `AT-OPS-01..04`, `AT-CFG-01` | Operational-record, health, redaction, lifecycle-measurement integration | `DEV-08` Done (bounded P0 operations slice) | Redacted event/log capture, separate liveness/readiness result, and safe measured/unavailable lifecycle evidence; provider-specific readiness, multi-worker composition, deployed telemetry, and deployment remain separate |

## P0 functional-requirement coverage

| Requirement group | Scenario route |
| --- | --- |
| `FR-01`, `FR-02`, `FR-19` — selection and validation | `AT-SEL-01..04` |
| `FR-03`, `FR-04`, `FR-09`, `FR-20` — order and lifecycle | `AT-CHK-01..03`, `AT-LIFE-01..03` |
| `FR-05`, `FR-10` — fixtures and labels | `AT-OFFER-01`, `AT-FIX-01..02`, `AT-RES-01..02` |
| `FR-06..08`, `FR-15`, `FR-21` — controlled live provider and provenance | `AT-SEL-04..05`, `AT-OFFER-04`, `AT-LIVE-01..05`, `AT-CFG-01` |
| `FR-11` — safe failure classification and bounded retry | `AT-LIVE-04`, `AT-RETRY-01` |
| `FR-12` — prevent duplicate final effects on repeated delivery/retry | `AT-RETRY-01`, `AT-LIVE-03..04` |
| `FR-14`, `FR-15`, `FR-16` — safe operations and health | `AT-OPS-01..03`, `AT-CFG-01` |
| `FR-18`, P0 role portion of `FR-23` — access boundaries | `AT-AUTH-01..05`, `AT-ORD-01`, `AT-LIFE-03`, `AT-OPS-01` |
| `FR-27` — fixture-demo registration boundary | `AT-REG-01..02` |
| `FR-28` — bounded persistent session and safe sign-out | `AT-AUTH-05` |
| `FR-25`, `FR-26` — map-first shell and non-pointer workflow | `AT-UX-01..05`, `AT-ORD-01`, `AT-SEL-01..02`, `AT-RES-01..02` |
| `FR-22` — offers and no-offer prevention | `AT-OFFER-01..04` |
| `FR-24` — simulated markers only | `AT-MAP-01..03` |

`FR-11` retry, `FR-12`, `FR-13`, `FR-17`, and the persisted analyst-review part of `FR-23` are P1. They do not block the P0 acceptance baseline.

## Delivered P1 evidence slice

| P1 story | Functional requirements | Implemented verification | Evidence and limitation |
| --- | --- | --- | --- |
| `US-08` Compare acquisition performance | `FR-13` | Domain evidence-shape tests; focused controlled-provider and fixture-worker PostGIS persistence tests; protected Buyer/Analyst PostGIS HTTP report test; isolated migration test | A terminal run gets one persisted record. Fixture values are explicitly unavailable. The unregistered live bridge records observed acquisition duration, lifecycle duration, produced preview bytes, and effective preview limits. The report exposes source plus AOI/date/collection context and never substitutes zero/fixture timing for missing catalogue/product/processing values. It is not an end-to-end live customer benchmark. |
| `US-06` Recover safely from transient failure | `FR-11`, `FR-12` | Deterministic domain retry-transition test; closed retry-policy/component tests; controlled confirmed-live PostGIS worker transaction test; guarded migration downgrade test | The unregistered live seam permits only unavailable, timeout, and rate-limit outcomes to take two durable retries (30 seconds then 60 seconds). Due-time claim filtering, terminal exhaustion/non-retry outcomes, safe diagnostic mapping, and no replay are covered. It is not normal Worker/Web composition, a hosted scheduler, or a real provider run. |
| `US-10` Clean up temporary acquisition data | `FR-17` | Exact-staging-filename filesystem tests; retention-policy and recurring-worker unit tests; controlled PostGIS audit-cycle/successful-investigation-preservation tests; guarded migration downgrade test | Only private `.preview-{guid}.tmp` staging artefacts older than 24 hours are eligible. Final opaque previews, unknown entries, directories, and reparse points remain untouched. Each hourly cycle stores path-free aggregate audit counts and a fixed outcome; cleanup failure does not mutate a successful investigation. It is not composed into the current worker, customer preview route, or production storage. |
| `US-13` Verify a fulfilled result operationally | persisted-review portion of `FR-23` | Domain immutability/terminal-state tests; focused PostGIS service persistence tests; protected Razor form contracts; protected PostGIS HTTP test; guarded migration test | A same-organisation Maritime Analyst can record exactly one `Usable` or `Requires follow-up` review on a terminal order. The database retains trusted reviewer ID, UTC time, and status in a separate one-to-one record; the source result stays unchanged. Authorised users see only its explicit operational-usability label and status, not a detection conclusion or reviewer identity. |

## Quality-requirement coverage

| Quality requirement | Scenario / verification route |
| --- | --- |
| `QR-01` | `AT-POL-01` plus every P0 `AT-*` scenario |
| `QR-02` | `AT-CTL-01`, `AT-LIFE-01`, `AT-FIX-01` |
| `QR-03` | `AT-FIX-02`, `AT-LIVE-05`, `AT-POL-01`, `AT-REG-01..02` |
| `QR-04` | `AT-OFFER-04`, `AT-LIVE-01..02` |
| `QR-05` | `AT-FIX-01`, `AT-POL-01` |
| `QR-06` | `AT-CFG-01`, `AT-OPS-02` |
| `QR-07` | This matrix, `AT-POL-01`, future logbook/evidence links |
| `QR-08` | `AT-LIVE-03..04` |
| `QR-09` | `AT-CTL-01`, `AT-RETRY-01`, `AT-RET-01` |
| `QR-10` | `AT-LIFE-01`, `AT-OPS-01`, `AT-OPS-04` |
| `QR-11` | `AT-RES-02`, `AT-MAP-02..03` |
| `QR-12` | `AT-AUTH-01..05`, `AT-REG-01..02`, `AT-ORD-01`, `AT-CHK-01..03` |
| `QR-13` | `DV-DEP-01` → [DEP-01–07](../../specs/verification/acceptance-catalogue.md#deployment--change-007). DEV-11A and PR #39 cover containers. [Private automatic upgrades](../thesis/logbook.md#private-automatic-upgrades) verified publication, images and health through [run 51387080170](https://github.com/mitanuriel/DarkVessels/actions/runs/51387080170). [Open checks](../../specs/changes/007-deployment/tasks.md) include public DNS/TLS, full archive restore and cross-version rollback. |
| `QR-14` | `AT-AUTH-03..04`, `AT-REG-01..02`, `AT-ORD-01`, `AT-LIFE-03`, `AT-OPS-01` |
| `QR-15` | `AT-MAP-01..02` |
| `QR-16` | `CI-01` workflow: formatter with IDE0059 (`CI-01A`), warning-free Release build, default fixture suites, explicit disposable PostGIS categories, and an independent separated-container build/size/non-root/no-SDK/migration/health smoke; main CD separately verifies the private fixture deployment. Live trials and the full browser journey remain outside CI. |
| `QR-17` | `AT-UX-01..05`, `AT-ORD-01`; existing `AT-SEL-01..02` keyboard/HTML paths; current semantic HTML/Node disclosure proof; fixture-browser viewport/focus evidence remains `DEV-10`. |

## Coverage result

In the previous baseline, all 52 P0 user-story acceptance criteria are mapped to one or more named scenarios in the catalogue. The [fixture contract v1](../../specs/verification/fixture-contract.md) and [test strategy](test-strategy.md) were approved at Gate A. Local evidence now includes domain/lifecycle/purchase rules, the unchanged exact fixture catalogue plus its compatible deterministic demonstration-option wrapper, real-PostGIS selection/order persistence and access across a newly authenticated client, fixture Identity session-versus-persistent-cookie claims and safe sign-out, draft validation, authenticated safe no-write paths, input/review-map contracts, the exact demo prefill, 31/32-day and reversed-date client/server guidance, trusted single-option `/purchase` routing with Available data fallback, checkout/order-status paths, controlled checkout collision recovery, and role-safe shell contracts. This remains partial implementation evidence—not a claim that formal browser keyboard/screen-reader execution, responsive visual/contrast evaluation, production Identity migration/backup, live acquisition, deployment, or the complete P0 platform has passed.

`DEV-09D` adds local offline evidence for the CDSE OAuth/Sentinel-1 catalogue adapter plus one authorised live OAuth/catalogue result. `DEV-09E` fixes catalogue discovery to IW/DV/HIGH and adds controlled Process/archive/exact-provenance/valid-pixel/canonical-PNG/store evidence plus one separately gated final live preview: 256×256, `28,668` bytes, `1,120 ms`, with its temporary store removed. `DEV-09F-A` adds a separate synthetic-provider persistence seam: it reconstructs the bounded request from one linked tracked order and selection, applies typed terminal outcomes, and persists only safe live metadata whose provenance is copied from the immutable selected offer. The disposable PostGIS proof does not persist a real CDSE result. `DEV-09F-B` proves local operational-schema migration compatibility for an empty database and the exact pre-live `EnsureCreated` baseline without changing the running demo. `DEV-09F-C` adds an unregistered atomic live-work claim and fresh aggregate reload; five controlled-provider/PostGIS tests prove the success, no-data, closed-failure, concurrent-claim, and no-implicit-replay paths. `DEV-09F-D` adds source-aware Buyer/Analyst presentation of the resulting persisted synthetic live shape, with no fixture map, opaque reference, or live preview-store composition. `P1-03` separately proves exact stale staging-file retention with a path-free audit and result preservation. These November checks predate the customer checkout trials below.

## Change 002 — first checkout slice, partial verification

[Acceptance examples](../../specs/changes/002-live-preview-checkout/specs.md) and [test layers](../../specs/changes/002-live-preview-checkout/tasks.md) apply with QR-01..04, QR-08..12, QR-14 and QR-17.

| Story | Requirements | Scenarios |
| --- | --- | --- |
| US-01 AC4, US-11 AC2/3/7, US-12 | FR-02/03/05/20/22 | AT-CHK-02/04/05 |
| US-04 AC6 | FR-06..08/19/21 | AT-LIVE-06 |
| US-05 AC4, US-15 | FR-09/25/26 | AT-LIFE-04 |
| US-07 AC4, US-00 | FR-04/09/10/15/18/21 | AT-RES-03..05 |

[First local and live results](../thesis/logbook.md#change-002-live-aarhus-checkout) cover CheckoutPostGisTests, ResultDetailsTests, WorkerCompositionTests, LiveProviderConfigurationTests and the client order-progress tests. See the change tasks for outstanding cases.

## Change 003 — two-click selection

[Two-click selection](../../specs/changes/003-rectangle-selection/specs.md) links US-01 (AC5), US-15, FR-01/02/19/26 and QR-17 to [AT-RECT-01 through AT-RECT-03](../../specs/verification/acceptance-catalogue.md#two-click-selection--change-003). [RECT-01 through RECT-03](../../specs/changes/003-rectangle-selection/tasks.md) record client, Web and fixture-browser evidence.

US-07 AC5, FR-08 and QR-17 → AT-VIEW-01/02 → [VIEW-01/02](../../specs/changes/004-scene-viewer/tasks.md) → ResultDetailsTests and client viewer checks.

## Change 005 — approved under TDD-05

[Sentinel-2 requirements](../../specs/changes/005-sentinel-2-preview/specs.md) → [scenario catalogue](../../specs/verification/acceptance-catalogue.md#sentinel-2-preview-scenarios--change-005) → [tasks](../../specs/changes/005-sentinel-2-preview/tasks.md). See [offline verification](../thesis/logbook.md#sentinel-2-offline-verification), then [two local live acquisitions](../thesis/logbook.md#live-optical-checkout) and [saved-order checks](../thesis/logbook.md#saved-image-controls-verification).

| Stories | Requirements | Examples | Tasks |
| --- | --- | --- | --- |
| US-01/02/03/12/15 | FR-01/02/07/10/22/26, QR-03/04/05 | AT-S2-01/02 | S2-01/02 |
| US-04/05/11 | FR-03/04/06/08/09/12/15/20/21, QR-08/09 | AT-S2-03/04 | S2-03 |
| US-00/07/15 | FR-18/19/21/25/26, QR-14/17 | AT-S2-05/06 | S2-04/05 |

US-07 AC5, FR-08, QR-17 → AT-VIEW-03/04 → [VIEW-03/04](../../specs/changes/006-scene-viewer-controls/tasks.md) → ResultDetailsTests, scene-viewer.test.mjs and saved-order browser checks.
