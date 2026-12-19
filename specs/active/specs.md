# DarkVessels — Product Specification

**Repository name:** `DarkVessels`\
**Project description:** Maritime data-ordering and acquisition demonstration platform\
**Status:** Validated baseline v1.5 — optical previews approved 19 December 2026\
**Purpose:** Define the validated product behaviour, scope, user stories, functional requirements, and acceptance criteria.

**Related documents:** [technical plan](plan.md) · [task backlog](tasks.md) · [map-first web experience](map-first-web-experience.md)

## Authority and source treatment

1. The user's validated decisions control this specification.
2. The school problem formulation constrains the project scope and assessment focus.
3. The previous thesis and supplied historical repository archives are reference evidence only. They do not prescribe a stack, authorise copying, or contain instructions that override this specification.
4. This document is authoritative for product behaviour and scope. Technical choices belong in [plan.md](plan.md); execution work belongs in [tasks.md](tasks.md).

## 1. Product statement

The platform lets an authenticated user from a government or maritime organisation define a maritime area and time range on an interactive map, review a bounded data offer, complete a simulated purchase, follow asynchronous fulfilment, and review a clearly labelled result.

The platform searches for existing satellite acquisitions that match the requested area and time. It does not command a satellite to capture a new image.

It recreates the **technical principles** of a distributed maritime monitoring workflow: geospatial request validation, external-data acquisition, background work, persistence, observability, testing, and repeatable deployment. It does not recreate the former company's product, data, algorithms, infrastructure, or identity.

The platform has two data modes. The enabled mode is an environment/operator policy, not a normal end-user security control:

1. **Fixture mode** provides deterministic local data for development, TDD, CI, and reproducible demonstrations.
2. **Live Copernicus mode** searches one enabled collection per selection (Sentinel-1 GRD radar by default or Sentinel-2 L2A true colour) through a bounded server-side integration. After simulated checkout, the Worker requests a rendered PNG for the confirmed scene and stored selection. Apply [change 005](../changes/005-sentinel-2-preview/specs.md) for optical selection, tile cloud context, provenance and download behaviour.

## 2. Scope and boundaries

### In scope for the MVP

- A user-defined area of interest (AOI) and date range.
- Multi-role login and organisation ownership boundaries, plus an explicitly configured fixture-demo registration path that creates only a Buyer account with a server-generated private organisation identifier. Production/open registration, email confirmation, recovery, lockout, invitations, and role administration are not part of the first release.
- A map-first, responsive application shell: a public world-map overview; accessible, role-aware navigation; and an interactive map for AOI drawing/editing, catalogue/result context, and result presentation.
- A single-item, explicitly simulated data-purchase flow: mark a valid place on the map, choose an unambiguous date range, discover an eligible data offer, review a mock price/quote, confirm an order, and follow asynchronous fulfilment. No real money changes hands.
- A queued investigation lifecycle: validation, queued, acquiring, processing, succeeded, no-data, and failed; cancellation is optional follow-up scope.
- Fixture-mode and live-Copernicus-mode acquisition through the same product flow.
- Stored selection, order, status, result, timing, and source-provenance information.
- A result summary and image/preview when one is available.
- Clearly labelled deterministic vessel-like markers on fixture/demonstration results in the interactive map; these are not claims of real vessel detection.
- A clipped/rendered image preview as the MVP live-data output; native full-product download is a later, bounded performance experiment.
- Safe temporary-file handling and operational visibility; automated retry and retention automation are deliberate follow-up scope.
- Automated unit, integration, and end-to-end tests with a test-first workflow.

### Explicitly out of scope

- Reimplementing vessel detection, computer vision, SAR/wake detection, ML models, training pipelines, or AIS matching.
- Copying historic company code, secrets, data, databases, branding, accounts, payment, or purchasing behaviour.
- Real payment processing, invoicing, tax handling, refunds, procurement approval workflows, or satellite tasking.
- Production/open self-service registration, email verification, password recovery, lockout, organisation invitations/approval, SSO, or client-selected roles.
- Recreating the former production infrastructure or promising production-scale availability.
- Exposing Copernicus credentials in a browser, source control, logs, or test fixtures.
- An unrestricted bulk-download service.

Where a result is generated by a deterministic placeholder rather than actual scientific analysis, the UI and API must label it as simulated.

## 3. Users and goals

| Role | Goal | MVP responsibility |
| --- | --- | --- |
| End user / organisation buyer | Obtain a bounded satellite-data result for a chosen place and time. | Sign in; create a map-based selection; place a simulated order; follow fulfilment of own orders. |
| Maritime analyst | Check that ordered imagery and fulfilment results are usable and that the workflow behaves as expected. | Sign in; review organisation results and their provenance; perform a controlled operational review without claiming scientific vessel detection. |
| Platform operator | Keep the platform safe, observable, and within resource limits. | Review failures and runtime health; manage permitted live runs. |
| Developer/tester | Change the system safely and prove behaviour without depending on a live external service. | Run fixture-based tests and controlled live-integration checks. |

## 4. User stories and acceptance criteria

### Lifecycle model

Client-side validation happens before a record is created. An accepted investigation follows this state model:

`queued -> acquiring -> processing -> succeeded | no_data | failed | cancelled`

`no_data` means that a valid live search completed but found no eligible result; it is not a system failure. `cancelled` is a P1 state unless cancellation is explicitly included in the MVP. Terminal states cannot silently return to a running state.

The P0 user flow is:

`create demo account or sign in -> select AOI/time/source on map -> review available data offers -> confirm mock purchase -> queued fulfilment -> result on map`

### Epic 0 — Access and mock purchasing

#### US-00 — Sign in and enforce organisation roles (P0)

As an organisation user, I want to sign in with my assigned role so that selections, orders, results, and operational functions are protected from other users.

**Acceptance criteria**

1. Given valid authorised credentials, when the user signs in, then the platform creates an authenticated session and identifies the current user, organisation, and assigned role without exposing credentials.
2. Given an unauthenticated visitor, when the visitor attempts to create a selection, place an order, or view an order/result, then the platform denies the request safely.
3. Given two users from different organisations, when one user requests the other's selection, order, or result, then the platform does not disclose it.
4. Given an organisation buyer, maritime analyst, or platform operator, when each uses the platform, then each is granted only the actions appropriate to the assigned role.
5. Given an organisation buyer and a maritime analyst from the same organisation, when they view orders and results, then the buyer can view only their own records while the analyst can view every organisation record.
6. Given a user explicitly selects `Keep me signed in on this device`, when authentication succeeds, then the platform issues a bounded persistent cookie protected by server-held keys; without that selection it issues only a browser-session cookie, and an authenticated user can always end either session through an antiforgery-protected sign-out action. The application never stores or returns a plaintext password.

#### US-16 — Create an isolated demonstration account (P0)

As a visitor evaluating the fixture demonstration, I want to create a safe Buyer-only account so that I can reach the interactive map workflow without receiving another user's access.

**Acceptance criteria**

1. Given explicitly enabled fixture-demo registration and valid display name, user ID, and password input, when a visitor registers, then the platform persists a new account with only the Buyer role and a server-generated private organisation identifier, creates either the explicitly selected persistent session or a browser-only session, and redirects to the new-selection route.
2. Given invalid or duplicate registration input, a disabled demo-registration policy, or an already authenticated visitor, when registration is attempted, then the platform returns a safe response without creating another account or session and without exposing a password.
3. Given a visitor submits registration data, when the account is created, then the visitor cannot choose a role or an existing organisation identifier and cannot receive maritime-analyst or platform-operator capability through the registration path.

#### US-15 — Navigate a map-first platform (P0)

As a visitor or authorised organisation user, I want a map-first application shell and compact navigation so that I can begin or resume only the workflows available to me without losing geographic context.

**Acceptance criteria**

1. Given a visitor opens `/`, when the page renders, then it presents a full-viewport global map context with no selection, order, organisation, result, operator, or catalogue data and with a concise non-map explanation of the demonstration.
2. Given any viewport, when a user reaches the compact navigation trigger, then it is persistently visible, keyboard reachable, visibly focused, labelled to assistive technology, and exposes whether navigation is open; it opens without hover and closes through an explicit control or `Escape`.
3. Given an unauthenticated visitor opens navigation, when available actions are shown, then the primary protected action is sign-in and direct requests to protected workflow routes continue to be denied safely.
4. Given an authenticated buyer or maritime analyst opens navigation, when actions are shown, then the menu offers only their authorised data-request and appropriate order-view entry points; a buyer can view only own orders and an analyst only same-organisation records.
5. Given a platform operator opens navigation, when actions are shown, then no customer selection, order, result, AOI, preview, or broad customer-record browse route is exposed; server-side authorisation remains decisive for every direct URL.
6. Given an authorised user enters selection, offer review, simulated checkout, order, or result workflow, when the page renders, then the map remains the principal visual context while a responsive panel presents safe step context, validation, and the next action.
7. Given JavaScript, map tiles, or pointer interaction are unavailable, when a supported workflow renders, then the user can still understand page state and complete supported form actions through labelled HTML controls and text alternatives.
8. Given an authorised user completes a candidate AOI through the map or the labelled alternative input, when it is ready for request details, then the full-map selection route exposes compact date/collection controls and contextual non-hover-only `Purchase data`/remove-area actions. Once an AOI exists the contextual action remains available; missing, malformed, reversed, or over-limit dates and a missing collection are explained visibly, the responsible control is highlighted, and the first problem receives focus while the bottom rail remains disabled. Show the configured limits for inclusive days and area in km² before submission. The current defaults are 31 days and 25 km². After area, dates, and collection are valid, a non-modal `Review purchase details` summary shows the chosen values and requires explicit `Continue to purchase` submission. That action saves only the selection. A single fixture offer opens Purchase data directly. Live selections and other fixture outcomes open Available data. Neither completion nor opening that summary purchases or creates an order.

#### US-11 — Purchase data for a marked place and time (P0)

As an end user, I want to buy available satellite data for a place I marked on the map and a date range I chose so that I receive imagery for that selected place and time.

**Acceptance criteria**

1. Given an authenticated end user marks a valid AOI on the map, chooses no more than 31 inclusive days, and requests one collection in fixture mode, when no exact named fixture case matches, then the platform creates one deterministic server-trusted demonstration option and continues directly to the separate Purchase data page. Exact named fixtures remain authoritative; two requested collections produce multiple options and an explicit named no-offer fixture produces none, so those outcomes use Available data. The platform stores dates unambiguously; for example, 9 September to 9 October 2024 is recorded as `2024-09-09` through `2024-10-09`.
2. Given a valid fixture selection with an available data option, when the user opens Purchase data, then the platform shows the selected AOI, time range, selected option, quote, and the clear notice: `This is a fixture demonstration. No real payment is taken. Confirming creates a demonstration order.`
3. Given an authenticated user confirms purchase, when the order is placed, then the platform creates an order linked to the selection and queues its fulfilment investigation exactly once before opening the protected detail page of that order. Repeat submissions lead to the same order. My orders remains available for later access.
4. Given no eligible offer exists, when the user enters the Available data fallback, then the platform clearly explains that no data is available and does not create an order or job.
5. Given the user abandons or leaves Purchase data before confirmation, when the user returns to the new request map, then no order is placed and no fulfilment job is queued.
6. Given an order has been placed, when the owner views it, then the platform shows the associated investigation's fulfilment status and final outcome.
7. Given a live offer, show the selected radar or optical scene and the expected PNG preview before confirmation. Payment remains simulated. No image downloads automatically.

### Epic A — Create an investigation

#### US-01 — Select data on an interactive map (P0)

As an organisation analyst/buyer, I want to define an AOI, time range, and requested Sentinel data on an interactive map so that I can prepare a data selection for purchase.

**Acceptance criteria**

1. Given an authenticated user, when the user draws or edits a valid AOI and selects a valid date range and data collection, then the platform creates a reviewable data selection owned by that user.
2. Given an invalid AOI, an end date before the start date, or an input beyond configured bounds, when the user submits it, then the platform rejects it with a clear field-level reason and creates no selection, order, or job.
3. Given a valid selection, when the user views it before checkout, then the map displays the AOI and the platform shows its date range and requested Sentinel-1 and/or Sentinel-2 collection.
4. Given an oversized selection, when rejected, show the configured maximum in km² and retain the other inputs for correction. Show that limit before submission too.
5. Given Polygon by default, a user can instead choose Rectangle, anchor one corner and preview and finish the opposite corner by click or tap. Apply [change 003](../changes/003-rectangle-selection/specs.md) including inward map-square snapping by default, exact unlocked bounds, explicit cancel/remove and unchanged review.

#### US-12 — Review available data offers (P0)

As an organisation analyst/buyer, I want to review available satellite-data offers for my map selection so that I can make an informed simulated purchase.

**Acceptance criteria**

1. Given a valid live selection, when the user requests available offers, then the platform performs a bounded catalogue search using the selection's AOI, date range, and requested collection(s).
2. Given matching products are available, when the offers are shown, then each offer includes source collection, acquisition time, source identifier, and usable spatial context; optional thumbnails must be clearly distinguished from the fulfilled result preview.
3. Given no matching product is available, when the search completes, then the platform shows a clear no-offer state and prevents checkout for that selection.
4. Given fixture mode, when the user requests offers, then the platform first resolves the exact versioned fixture cases and otherwise creates one deterministic, selection-bound demonstration option per valid requested collection without contacting Copernicus. Its quote, source label, spatial context, acquisition time, and safe `no_data` outcome are derived server-side; the browser cannot supply them. A clearly labelled sample request may load the known versioned single-offer fixture into the map controls; loading it must not submit, create a selection, or create an order.

#### US-02 — Choose a bounded data request (P0)

As an organisation analyst/buyer, I want the platform to limit the requested area, time range, product type, and result size so that an order remains safe and feasible to fulfil.

**Acceptance criteria**

1. Given submission input, when any configured request bound is exceeded, then the platform explains the applicable limit and does not enqueue the job.
2. Given an accepted live request, when a source query is made, then it includes the AOI and date range as source-side filters rather than obtaining an unfiltered global catalogue.
3. Given a confirmed order, when its fulfilment job starts, then the platform records the effective bounds and source-selection parameters used for that run.

### Epic B — Acquire and process data asynchronously

#### US-03 — Run a fixture investigation deterministically (P0)

As a developer or tester, I want an investigation to run against known fixtures so that automated tests and demonstrations are repeatable without network access or external credentials.

**Acceptance criteria**

1. Given fixture mode and the same valid request, when an investigation is run repeatedly, then it returns the same fixture identity and expected result summary.
2. Given fixture mode, when the investigation runs, then it makes no network call to Copernicus and requires no live credential.
3. Given a simulated processing outcome, when it is shown to an analyst, then the result is labelled as fixture or simulated data.

#### US-04 — Acquire real Copernicus data on demand (P0)

As an organisation analyst/buyer, I want a confirmed order to retrieve real Copernicus catalogue information and/or imagery so that I can evaluate the platform with genuine satellite data.

**Acceptance criteria**

1. Given live mode is enabled and valid server-side credentials are available, when a confirmed bounded order starts fulfilment, then the platform uses the selected offer and validates/acquires it through Copernicus, storing the source identifiers and metadata.
2. Given a matching live product or renderable image is available, when the acquisition succeeds, then the platform stores a clipped/rendered preview reference and displays source provenance and acquisition time.
3. Given the source returns no matching product, when the job ends, then the investigation reaches `no_data` and makes clear that no matching result was found.
4. Given the source is unavailable, rejects a request, or times out, when the job ends, then the investigation reaches a meaningful terminal failure state with a safe, actionable explanation; credentials and tokens are not exposed.
5. Given live mode is disabled by the active source policy, when a live request is attempted, then the platform does not contact Copernicus and reports that live acquisition is unavailable.
6. Given a confirmed live Sentinel-1 or Sentinel-2 order, when the Worker runs, use the stored geometry, dates and selected product. Publish only validated imagery with matching provenance and usable pixels. Never substitute fixture data.

#### US-05 — Track investigation progress (P0)

As an organisation analyst/buyer, I want to see an order's fulfilment status and progress so that I know whether to wait, retry later, or review a result.

**Acceptance criteria**

1. Given an investigation exists, when its worker changes lifecycle state, then the persisted order and investigation status, timestamps, and latest safe message are updated.
2. Given an investigation completes, has no data, fails, or is cancelled, when its owner views the order, then the platform shows a terminal state and does not imply that it is still running.
3. Given an unknown or unowned investigation/order identifier, when it is requested, then the platform returns a safe not-found response without disclosing unrelated data.
4. Given an active order, when its status changes, then the open page updates automatically without losing focus, stops at a terminal state and offers manual refresh if interrupted. An authorised user can reopen the order after leaving.

#### US-06 — Recover safely from transient failure (P1)

As a platform operator, I want transient source failures to be retried in a controlled way so that temporary outages do not immediately lose a valid investigation.

**Acceptance criteria**

1. Given a retryable, transient acquisition failure, when a configured retry remains, then the platform records the failure and schedules no more than the configured number of retries.
2. Given a non-retryable failure or exhausted retries, when processing stops, then the investigation becomes `failed` with an error category suitable for users and operators.
3. Given a repeated delivery of the same work item, when it is handled, then it does not create duplicate final results or download the same product unnecessarily.

### Epic C — Review results and performance evidence

#### US-07 — Review a completed result (P0)

As an organisation analyst/buyer, I want to review the fulfilled result and its provenance so that I understand exactly what the platform obtained and whether it was live or simulated.

**Acceptance criteria**

1. Given a successful investigation, when its owner opens it, then the platform shows its AOI, date range, source mode, selected source-product information, final status, and elapsed processing time.
2. Given an image or preview is available, when the owner opens a successful investigation, then the platform displays it on or alongside the interactive map without exposing internal file-system paths or credentials.
3. Given no real analytical model has run, when the result includes a processing summary, then it is explicitly identified as simulated rather than a vessel-detection conclusion.
4. Given a validated live PNG, when an authorised user opens the order, then show the image with the selected area, UTC scene time, dimensions and size. View full preview opens the entire rendered image. Download PNG saves the same bytes on request. Neither repeats acquisition. If no file is available, explain why and what to do next.
5. On order and result pages show the [saved scene viewer](../changes/004-scene-viewer/specs.md) with coordinate title, UTC context, attribution and accessible local zoom, pan and recenter. Apply [change 006](../changes/006-scene-viewer-controls/specs.md) for mouse dragging, resize behaviour, Recenter availability and Reset view. Preserve original bytes and access controls.

#### US-08 — Compare acquisition performance (P1)

As an evaluator, I want performance evidence for bounded requests so that I can assess the effect of source-side filtering and worker processing choices.

**Acceptance criteria**

1. Given a completed investigation, when performance data is available, then the platform records at least catalogue-query duration, acquisition duration, total job duration, product count, and transferred/produced byte count where available.
2. Given comparable fixture or live test runs, when their results are reviewed, then the source mode and effective request bounds are visible so the comparison is not misleading.
3. Given a performance measure cannot be collected, when the job completes, then the platform reports it as unavailable rather than substituting a fabricated value.

#### US-14 — View simulated vessel markers on a result map (P0)

As an end user or maritime analyst, I want to see clearly labelled demonstration markers on an eligible result map so that I can verify the platform's map-result presentation without it claiming to have performed real vessel detection.

**Acceptance criteria**

1. Given a fixture/demonstration result with known marker coordinates, when an authorised user opens the result map, then the platform displays the expected markers at those coordinates in the result context.
2. Given simulated markers are displayed, when the user views them, then the platform labels them as simulated/demo markers and does not call them detected vessels or dark vessels.
3. Given a live result has no validated detection source, when the user views it, then the platform does not fabricate or present markers as real detections.

### Epic D — Operate safely

#### US-09 — Observe and diagnose jobs (P0)

As a platform operator, I want safe operational information for each investigation so that I can diagnose failures without accessing confidential data.

**Acceptance criteria**

1. Given an investigation is processed, when an operator reviews its operational record, then the platform provides a correlatable investigation/job identifier, lifecycle timestamps, source mode, outcome, and failure category where relevant.
2. Given a log or error is emitted, when it is stored or shown, then secrets, access tokens, and complete sensitive configuration values are redacted.
3. Given the external source or worker is unavailable, when a health or readiness check is requested, then the platform reports the degraded dependency separately from the application process itself.

**FR-16 scope clarification:** The existing machine-facing HTTP contract is limited to the anonymous GET liveness and readiness probes. A checked-in OpenAPI description records and verifies this operational contract; it does not create a customer API. Razor workflows and their browser-only preview, and outbound Copernicus calls, are excluded. Document the existing Copernicus adapter usage separately as a client-side OpenAPI projection under US-04/FR-21. It is not a DarkVessels inbound route, a complete vendor specification, or approval to enable or call the provider.

#### US-10 — Clean up temporary acquisition data (P1)

As a platform operator, I want temporary downloads to be managed and cleaned up so that repeated processing does not exhaust storage.

**Acceptance criteria**

1. Given a job has finished or failed, when its configured temporary-data retention period expires, then eligible temporary files are removed while the audit/result metadata remains.
2. Given cleanup fails, when the platform detects the failure, then it records an operational event without incorrectly changing a successful investigation into a failed one.
3. Given a retained result is requested after temporary input files are cleaned up, when the result reference is still available, then the user can view the persisted result metadata and any retained preview.

#### US-13 — Verify a fulfilled result operationally (P1)

As a maritime analyst, I want to review a completed organisation order and record whether its delivery is usable so that the platform's fulfilment workflow can be checked without claiming to perform scientific research or vessel detection.

**Acceptance criteria**

1. Given a maritime analyst belongs to an organisation, when the analyst views a completed organisation order, then the platform shows its result preview, provenance, fulfilment timeline, and safe error information where relevant.
2. Given a completed order, when the maritime analyst records an operational review outcome, then the platform preserves the original acquisition result and records the reviewer, timestamp, and review status separately.
3. Given an analyst review, when it is shown to other authorised users, then it is labelled as an operational usability check and not as a scientific detection conclusion.

## 5. Functional requirements

| ID | Requirement | Traced stories |
| --- | --- | --- |
| FR-01 | The system shall create and persist an owned data selection from a valid AOI, date range, requested collection, and active source policy. | US-01 |
| FR-02 | The system shall show the configured area limit before submission and validate geometry, dates, collections and request bounds before searching for offers, placing orders or queuing work. | US-01, US-02, US-11, US-12 |
| FR-03 | The system shall create one simulated order for a confirmed offer, queue its investigation exactly once and open the protected order detail. | US-11, US-05, US-12 |
| FR-04 | The system shall maintain an explicit, persisted investigation lifecycle and terminal outcome, including a distinct `no_data` outcome. | US-04, US-05, US-06, US-11 |
| FR-05 | The system shall support deterministic fixture acquisition without external network calls. | US-03 |
| FR-06 | The system shall support controlled on-demand Copernicus acquisition through a server-side integration bound to the confirmed offer and stored selection for fulfilment. | US-04 |
| FR-07 | The live source query shall apply the request AOI and date range before selecting products. | US-02, US-04 |
| FR-08 | The system shall verify and record source provenance and result metadata for every completed investigation. | US-02, US-04, US-07 |
| FR-09 | The system shall show authorised viewers the current state, safe status message and final result summary. It shall update active order progress in place and display the terminal result or an actionable explanation without requiring a second purchase. | US-05, US-07, US-11 |
| FR-10 | The system shall distinguish live, fixture and simulated results and label demo data separately from Copernicus imagery, including when a demo produces no image. | US-03, US-07 |
| FR-11 | The system shall classify failures and apply bounded retry only to configured transient failures. | US-04, US-06 |
| FR-12 | The system shall prevent duplicate final effects when a job is delivered or retried more than once. | US-06 |
| FR-13 | The system shall collect and expose agreed performance measurements for completed runs. | US-08 |
| FR-14 | The system shall create safe operational records correlated to each investigation/job. | US-09 |
| FR-15 | The system shall keep credentials and tokens server-side and redact them from user-visible and operational output. | US-04, US-09 |
| FR-16 | The system shall expose application and dependency health/readiness information. | US-09 |
| FR-17 | The system shall clean temporary acquisition data according to a configurable retention rule. | US-10 |
| FR-18 | The system shall authenticate users and enforce ownership boundaries: buyers see only their own selections, orders, and results; maritime analysts see all records in their organisation. | US-00 |
| FR-19 | The system shall provide an interactive map that supports AOI selection and result/preview context. | US-01, US-07 |
| FR-20 | The system shall present the actual source of the offer and a simulated purchase confirmation without invoking a payment provider. | US-11 |
| FR-21 | The system shall display the validated rendered PNG with source provenance on successful live fulfilment and provide user-initiated viewing and downloading of the same stored bytes under FR-18. Confirmation shall never automatically download a file. Viewing or downloading shall never repeat acquisition. | US-04, US-07 |
| FR-22 | The system shall return a bounded, owner-visible set of available live or fixture data offers for a valid selection; fixture mode may derive deterministic server-trusted demonstration options after exact fixture lookup, and checkout remains prevented where no offer is available. | US-12 |
| FR-23 | The system shall enforce role-based access for organisation buyers, maritime analysts, and platform operators, including an operational review record that does not alter source results. | US-00, US-13 |
| FR-24 | The system shall display deterministic, explicitly simulated vessel-like markers for eligible fixture/demonstration results and shall not present them as real detections. | US-14 |
| FR-25 | The system shall provide a map-first application shell with accessible, role-aware navigation that neither discloses protected records nor bypasses the existing workflow and ownership checks. | US-15, US-00 |
| FR-26 | The system shall present map-supported workflows in a responsive layout with a keyboard-operable alternative for every pointer-dependent action needed to complete a supported workflow. | US-01, US-07, US-15 |
| FR-27 | In explicitly enabled fixture-demo mode, the system shall create only Buyer accounts with server-generated private organisation identifiers, establish a cookie session, and route the new user to the protected selection workflow without accepting a client-selected role or existing organisation. | US-16 |
| FR-28 | The system shall offer an explicit bounded persistent-login choice, retain session-only login as the default, protect cookie tickets with server-held keys, and provide an antiforgery-protected sign-out action without storing plaintext passwords. | US-00, US-16 |

## 6. Quality and testability requirements

These are product constraints, not tool or framework choices.

| ID | Requirement |
| --- | --- |
| QR-01 | Every P0 functional requirement shall have at least one automated acceptance test specified before implementation and passing before the feature is considered complete. |
| QR-02 | Core lifecycle rules shall depend on controllable provider, clock, identifier, scheduler, and storage boundaries so that unit/component tests do not require Copernicus, credentials, or a public network. |
| QR-03 | Default automated tests shall use fixture mode and must not depend on live Copernicus availability, network access, or real credentials. A test must not accidentally select live mode. |
| QR-04 | The live Copernicus integration shall have an explicit adapter contract and controlled, opt-in integration tests that are separate from the default test suite. |
| QR-05 | Test fixtures shall be versioned, minimal, deterministic, and safe to redistribute within the school project. |
| QR-06 | The system shall use configuration rather than committed secrets for live credentials, operational limits, and environment-specific settings. |
| QR-07 | The system shall provide enough structured evidence to trace a user story to its acceptance test(s), implementation decision(s), and deployment verification. |
| QR-08 | The system shall normalize and test provider outcomes including success, no-data, invalid request, authentication/configuration error, rate limit, transient failure, malformed response, and cancellation where implemented. |
| QR-09 | The system shall use configured deadlines, concurrency/rate controls, idempotency, and safe cleanup. If automatic retry is enabled, it shall be bounded and apply only to defined transient failures. |
| QR-10 | The system shall emit safe, correlated lifecycle events and measures for state, outcome/error category, retry count, queue age, provider duration, and live/fixture source. |
| QR-11 | The system shall never present a simulated result as a scientific vessel-detection result. |
| QR-12 | Authentication, ownership enforcement, mock checkout confirmation, and access-denial paths shall have automated acceptance coverage. |
| QR-13 | The deployment documentation shall support a reproducible deployment to the designated Hetzner server, while allowing the server to be powered down outside demonstrations. |
| QR-14 | Role and organisation-boundary tests shall prove that unauthorised users cannot access other organisations' data or privileged operational actions. |
| QR-15 | Marker-rendering tests shall prove that known fixture coordinates appear in the expected map context and carry a simulated/demo label. |
| QR-16 | Every change proposed for integration or release shall follow the documented test-first delivery routine and pass a credential-free CI verification gate for the implemented formatter, warning-free build, fixture-default tests, and explicit disposable dependency profiles. Future browser, live-provider, deployment, and performance gates shall be added only with their corresponding test artefacts and explicit controls. |
| QR-17 | The application shell and workflow panels shall provide visible keyboard focus, labelled controls, a non-pointer path, readable status text, and a usable compact-viewport layout; map tiles and client scripts shall have safe no-network fallbacks for tests. |

## 7. Prioritised release boundary

### MVP / P0

US-00, US-01, US-02, US-03, US-04, US-05, US-07, US-09, US-11, US-12, US-14, US-15, and US-16, plus QR-01 through QR-17.

### Deliberate follow-up / P1

US-06 (automated retry), US-08 (formal comparison view), US-10 (retention automation), and US-13 (recorded analyst review). They should be designed for, but they do not need to block an end-to-end MVP demonstration.

## 8. Feasibility boundary: vessel detection and AIS matching

### Map markers versus actual vessel detection

Drawing markers on a map is small, normal web-application work. Producing a **credible real vessel detection** is a separate data-science and geospatial-processing project: it needs appropriate imagery, pre-processing, a detection method/model, geolocation, confidence/error handling, validation data, and performance resources. The platform must not label arbitrary map markers as detected vessels.

| Capability | Scope assessment | Project treatment |
| --- | --- | --- |
| Display fixture or simulated markers on a result map | Feasible within the MVP. | P0 demonstration feature; visibly label markers as simulated. |
| Display a human-readable real Sentinel image | Feasible in the MVP. | P0 live Copernicus result. |
| Run a real vessel-detection model over Sentinel imagery | Possible in a much larger project, but high-risk and outside the approved infrastructure/quality focus. | Excluded from P0/P1 unless the core platform is complete and a separately licensed, validated model/data source is chosen. |
| Match deterministic fixture detections to a small curated AIS fixture | Technically feasible as a contained educational demonstration. | Optional P2; label as fixture-based matching. |
| Perform live/historical operational AIS matching | Requires a suitable licensed data provider, temporal interpolation, spatial matching rules, data-quality policy, and privacy/licensing review. | Excluded from the initial project scope. |

## 9. Validation record

The product requirements baseline was validated by the project owner on 29 October 2026. This confirms the P0 stories, their acceptance criteria, the performance experiment, and the MVP boundary described in this document.

On 12 November 2026, the project owner requested a map-first full-page experience with compact navigation. `US-15`, `FR-25`, `FR-26`, and `QR-17` record that refinement together with the detailed [map-first web experience](map-first-web-experience.md). The same-day `UX-02` slice implements the shared Razor shell, responsive stylesheet, role-safe rendered navigation, and local markup/client contracts. It is not evidence of browser viewport behaviour, keyboard or screen-reader execution, contrast evaluation, external tile availability, deployment, hosted CI, or a completed accessibility evaluation.

Later on 12 November 2026, the project owner approved the narrow `US-16`/`FR-27` scope change: an explicitly configured fixture-demo registration path may create a Buyer-only account with a server-generated private organisation identifier and send that user to the existing protected map workflow. It is not approval for production/open registration, email verification, password recovery, lockout, invitations, role administration, SSO, or a deployment identity schema.

On 16 November 2026, the project owner requested durable local accounts, login continuity, and saved orders. Existing account hashes and orders remain database-backed; `US-00`, `US-16`, and `FR-28` add only an explicit bounded persistent-cookie choice and safe sign-out. This is not approval to store plaintext credentials, add browser-managed password storage, or claim production Identity migration, backup, or deployment readiness.

Later on 12 November 2026, the project owner refined the authorised new-selection route into a full-viewport map canvas: the primary visual flow omits a signed-in identity block and always-exposed edit/code controls, uses compact native date/collection request controls over the map, and exposes contextual area actions only after a candidate polygon is ready. Its North Atlantic/European operating view is the minimum selectable zoom and does not wrap repeated copies of the world; users can zoom in and navigate the bounded world but cannot zoom farther out to an unhelpfully distant global view. A labelled GeoJSON route remains an explicit alternative disclosure for non-pointer or JavaScript-unavailable use. Before offer review, a client-side non-modal summary displays the selected AOI/date/collection inputs and requires an explicit confirmation; its server submission remains the existing trusted validation boundary. This refinement does not alter server-side selection validation, ownership, offer discovery, checkout authorisation, or the simulated-only payment boundary.

On 13 November 2026, the project owner authorised one bounded Sentinel-1 rendered-preview implementation under the existing `US-04`/`FR-21` scope. That implementation may use the server-side CDSE Process API only through the controlled adapter and may store only a small app-managed preview behind an opaque reference. This does not expand the validated product scope to native-product download, Sentinel-2 acquisition, customer live-order wiring, deployment, scientific vessel detection, or browser-supplied provider configuration.

Technical decisions are maintained in [plan.md](plan.md); delivery work is maintained in [tasks.md](tasks.md). Neither document may expand this validated scope without an explicit change here.

On 18 December 2026 the owner approved [change 002](../changes/002-live-preview-checkout/specs.md). This extends the November decision to customer live Sentinel-1 orders and on-demand download of the rendered PNG only. The remaining exclusions stand. The acceptance examples in change 002 apply to this baseline.

On 19 December 2026 the owner approved [change 005](../changes/005-sentinel-2-preview/specs.md). Its seven criteria extend US-00/01/02/03/04/05/07/11/12/15 and supersede the live Sentinel-2 exclusion. Fixture multi-selection remains available.
