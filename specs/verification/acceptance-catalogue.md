# DarkVessels — P0 Acceptance-Test Catalogue

**Status:** Specified — selected foundation behaviour is automated and executed; the full P0 catalogue remains pending\
**Purpose:** Define the testable behaviour before production code is created. This is the source catalogue for later C# domain, integration, browser, and opt-in live tests.

**Related documents:** [product specification](../active/specs.md) · [traceability matrix](../../docs/testing/traceability.md) · [technical plan](../active/plan.md)

## Test policy

1. Every default automated test uses safe, versioned fixtures. It must not require Copernicus, credentials, or public-network access.
2. A **provider-contract** test uses a controlled fake provider and captures its requested inputs and normalised outcome.
3. A **live opt-in** test is separate from the default suite and may run only when a deliberate environment configuration enables it.
4. A negative scenario asserts both the safe response and the absence of the prohibited persisted effect.
5. These are acceptance scenarios, not implementation instructions. The C# tests created later may use several layers to make one scenario pass.

## Common fixture terms

| Term | Meaning in the test catalogue |
| --- | --- |
| Buyer A / Buyer B | Distinct users in the same organisation, used to prove own-record visibility. |
| Analyst A | A maritime analyst in Buyer A's organisation. |
| Buyer C | A buyer in another organisation, used to prove cross-organisation denial. |
| Operator | A test user granted the final platform-operator permission by the authorisation design. |
| Valid selection | A known safe GeoJSON AOI, ISO date range, allowed collection, and values within the final configured bounds. |
| Fixture mode | The active source policy selects deterministic local fixture data only. |
| Live mode | The active source policy permits the server-side Copernicus adapter. It is never selected by default tests. |

Concrete size, date-span, offer-count, and preview-size limits will be set in the fixture contract and configuration design. These scenarios intentionally test the configured policy rather than inventing those values now.

## Access and ownership

### AT-AUTH-01 — Create a safe authenticated session

**Trace:** `US-00` AC1; `FR-18`; `QR-12`\
**Source / planned layers:** Fixture/default; browser acceptance and authorisation integration

**Given** Buyer A has valid authorised fixture credentials.\
**When** Buyer A signs in.\
**Then** an authenticated session identifies Buyer A, their organisation, and buyer role; no credential value appears in the response, page, or operational output.

### AT-AUTH-02 — Deny unauthenticated state-changing and record-view actions

**Trace:** `US-00` AC2; `FR-18`; `QR-12`\
**Source / planned layers:** Fixture mode; disposable-PostGIS integration; browser acceptance remains `DEV-10`

**Given** an unauthenticated visitor.\
**When** the visitor attempts to create a selection, confirm checkout, or view an order or result.\
**Then** the request is safely denied and the selection, order, investigation, and result counts are unchanged.

### AT-AUTH-03 — Prevent cross-organisation disclosure

**Trace:** `US-00` AC3; `FR-18`; `QR-14`\
**Source / planned layers:** Fixture/default; persisted-resource authorisation integration

**Given** Buyer A owns a selection, order, or result and Buyer C belongs to another organisation.\
**When** Buyer C requests that record by its identifier.\
**Then** the platform returns a safe not-found or denial response and exposes no record metadata.

### AT-AUTH-04 — Enforce role and own-record visibility

**Trace:** `US-00` AC4-5; `FR-18`; P0 role portion of `FR-23`; `QR-12`; `QR-14`\
**Source / planned layers:** Fixture/default; browser and authorisation integration

**Given** Buyer A, Buyer B, Analyst A, and Operator have their fixture roles.\
**When** each requests records and role-protected actions.\
**Then** each buyer sees only their own records, Analyst A sees all records from their organisation, permitted actions succeed, and unauthorised privileged actions are denied server-side.

### AT-AUTH-05 — Choose bounded login continuity and sign out safely

**Trace:** `US-00` AC6; `US-16` AC1; `FR-28`; `QR-12`\
**Source / planned layers:** Fixture/default Web integration; fixture browser remains `DEV-10`

**Given** a valid stored fixture account and the sign-in or registration form.\
**When** the user submits without selecting `Keep me signed in on this device`, submits again with that explicit choice, and later signs out through the authenticated navigation.\
**Then** the first response contains only a browser-session authentication cookie, the opted-in response contains a bounded HttpOnly persistent cookie protected by server-held keys, the sign-out POST invalidates the ticket, and no response or cookie contains the password.

### AT-REG-01 — Create an isolated fixture-demo Buyer account

**Trace:** `US-16` AC1; `FR-27`; `QR-01`; `QR-03`; `QR-12`; `QR-14`\
**Source / planned layers:** Explicit fixture-demo mode; default Web integration; fixture browser remains `DEV-10`

**Given** fixture-demo registration is explicitly enabled and an unauthenticated visitor supplies a valid display name, user ID, and password.\
**When** the visitor submits the antiforgery-protected registration form.\
**Then** exactly one new identity record has only Buyer membership and a server-generated private organisation identifier; the response carries a new authenticated session and redirects to `/selections/new`, where the interactive selection map is available.

### AT-REG-02 — Refuse unsafe fixture-demo registration outcomes

**Trace:** `US-16` AC2-3; `FR-27`; `QR-01`; `QR-03`; `QR-12`; `QR-14`\
**Source / planned layers:** Explicit fixture-demo mode; default Web integration

**Given** registration is disabled, a user ID already exists, submitted values are invalid, or a session already exists.\
**When** a registration route or form submission is attempted.\
**Then** the application returns a safe non-success response, creates no extra identity/session, renders no password value, and accepts no client-supplied role or existing organisation identifier.

## Map-first shell and navigation

### AT-UX-01 — Present a public map-first home safely

**Trace:** `US-15` AC1; `FR-25`, `FR-26`; `QR-17`\
**Implemented evidence:** Fixture/default markup contract; fixture browser remains planned

**Given** an unauthenticated visitor opens `/`.\
**When** the home page renders at a normal desktop or compact viewport.\
**Then** it presents a full-viewport global map context and concise non-map explanation, exposes a discoverable navigation trigger, and contains no selection, order, organisation, result, operator, or catalogue data.

The named overview references a status that remains readable without scripts and announces a tile failure once.

### AT-UX-02 — Keep compact navigation accessible and role-safe

**Trace:** `US-15` AC2 to AC5; `US-00` AC2 to AC5; `US-16` AC1 to AC3; `FR-18`, `FR-23`, `FR-25`, `FR-27`; `QR-12`, `QR-14`, `QR-17`\
**Implemented evidence:** Fixture/default authorisation/markup contract and Node disclosure contract; fixture browser remains planned

**Given** a visitor, Buyer A, Analyst A, and Operator each open the compact navigation with a keyboard.\
**When** they open it, navigate its links, close it through `Escape` or the explicit close control, and request a protected URL directly.\
**Then** the trigger reports its state and returns focus predictably; a fixture-demo visitor sees Create demo account and Sign in only when the registration policy is enabled; each authenticated role sees only its appropriate implemented entry points, including its POST-only antiforgery-protected Sign out action and an order view where authorised; and direct-route server authorisation continues to deny inaccessible actions regardless of whether a link was visible.

### AT-ORD-01 — List only orders visible to the current organisation user

**Trace:** `US-00` AC3–5; `US-15` AC4; `FR-18`, `FR-25`; `QR-12`, `QR-14`, `QR-17`\
**Source / planned layers:** Fixture/default Web contract and disposable PostGIS authorisation integration; fixture browser remains `DEV-10`

**Given** Buyer A, Analyst A, Buyer B in the same organisation, Buyer C in another organisation, and Operator have persisted fixture orders.\
**When** each requests the protected `/orders` index or opens compact navigation.\
**Then** Buyer A receives only their own safe order summaries, including after a new client reauthenticates to the same stored account; Analyst A receives only same-organisation safe summaries, and Buyer C never receives Buyer A's records. The anonymous visitor is challenged, Operator is denied with no customer list or navigation link, and no response exposes owner, organisation, selection, checkout confirmation, correlation, preview, or raw diagnostic values.

### AT-UX-03 — Retain a non-pointer path through map-supported selection

**Trace:** `US-15` AC7; `US-01` AC1 to AC2; `FR-19`, `FR-26`; `QR-17`\
**Source / planned layers:** Fixture/default Web contract; fixture browser

**Given** an authorised buyer or analyst has no usable pointer interaction, map tiles, or JavaScript.\
**When** they open the new-selection workflow and use the explicit labelled `Alternative area input` disclosure to enter valid or invalid GeoJSON/date/collection values through labelled HTML controls.\
**Then** the page explains its state, retains the labelled GeoJSON alternative, applies the same server-side validation, and shows clear text feedback without relying on the map to submit the request.

The named interactive map retains instructions and status. Tile failure leaves the alternative usable. On review, the named map exposes attribution links separately from the description.

### AT-UX-04 — Keep the map/canvas shell usable across viewports

**Trace:** `US-15` AC2 and AC6; `FR-25`, `FR-26`; `QR-17`\
**Source / planned layers:** Fixture browser at controlled desktop and compact viewport sizes

**Given** an authenticated user opens a selection, offer, checkout, order, or result page at desktop and compact viewports.\
**When** the shared map/canvas shell renders and the user tabs through its primary actions.\
**Then** a full-map selection view keeps compact date/collection controls, contextual actions, status text, and the map fallback readable; overlays stack or constrain safely on a compact viewport; navigation does not depend on hover; and no focus trap prevents leaving a panel or closing navigation.

### AT-UX-05 — Keep candidate-area controls contextual and safe

**Trace:** `US-15` AC7 to AC8; `US-01` AC1 to AC2; `FR-02`, `FR-25`, `FR-26`; `QR-17`\
**Source / planned layers:** Fixture/default Web and client contract; fixture browser

**Given** an authorised Buyer or Maritime Analyst completes a polygon of at least three points or a two-click rectangle or square through the map or a valid GeoJSON alternative.\
**When** the candidate becomes complete.\
**Then** a map-contextual `Purchase data` action and Remove area action appear. `Purchase data` is enabled once an AOI exists; missing dates/collection, malformed or reversed dates, and a range above the displayed 31-inclusive-day maximum receive a concrete visible message, warning treatment, and focus on the first responsible control, while the bottom rail stays disabled. The enhanced-only demo prefill still uses the exact `selection-valid-s1` request without submitting. When all details are valid, `Review purchase details` requires explicit `Continue to purchase`; it saves only the selection. A single trusted option goes directly to Purchase data, whereas multiple/no options go to Available data. None of these actions creates an order or takes payment. Server-returned AOI errors keep the alternative input visible; changing the area clears that stale state. The bounded map and no-JavaScript alternative remain available.

## Selection and request bounds

### AT-SEL-01 — Persist a valid reviewable map selection

**Trace:** `US-01` AC1 and AC3; `US-11` AC1; `FR-01`; `FR-19`\
**Source / planned layers:** Fixture/default; browser, domain, and PostGIS integration

**Given** an authenticated buyer or analyst enters a valid AOI, `2024-09-09` through `2024-10-09`, and one or both allowed Sentinel collections.\
**When** the selection is submitted.\
**Then** one owned, reviewable selection is persisted; its map displays the AOI and its review details show the unambiguous dates and requested collection set.

### AT-SEL-02 — Reject invalid selection input without side effects

**Trace:** `US-01` AC2; `FR-02`\
**Source / planned layers:** Fixture/default; domain validation and integration

**Given** an authenticated user submits a malformed or invalid AOI, an end date before the start date, or no valid collection.\
**When** the request is validated.\
**Then** the relevant field-level reason is returned and no selection, order, or investigation is persisted.

### AT-SEL-03 — Enforce every configured request bound

**Trace:** `US-02` AC1; `FR-02`; `QR-09`\
**Source / planned layers:** Fixture/default; domain validation and integration

**Given** a request exceeds one configured area, time-range, collection, or result-size bound.\
**When** it is submitted or an offer search is requested.\
**Then** the platform names the applicable limit and does not search, persist an order, or enqueue work.

### AT-SEL-04 — Send source-side AOI and date filters

**Trace:** `US-02` AC2; `FR-07`\
**Source / planned layers:** Controlled fake-provider contract; live opt-in confirmation later

**Given** an accepted live selection and a capturing fake provider.\
**When** the catalogue request is made.\
**Then** the captured request includes the AOI, date range, selected collection set, and configured bounds; it is not an unfiltered global-catalogue request.

### AT-SEL-05 — Preserve effective run parameters

**Trace:** `US-02` AC3; `FR-08`\
**Source / planned layers:** Fixture/default; worker integration

**Given** a confirmed order with accepted bounds and source-selection parameters.\
**When** its investigation starts.\
**Then** the effective parameters for that run are recorded with the investigation and remain available for result/provenance review.

## Offers and simulated checkout

### AT-OFFER-01 — Return deterministic fixture offers offline

**Trace:** `US-12` AC4; `FR-05`; `FR-22`; `QR-03`; `QR-05`\
**Source / planned layers:** Fixture/default; component and provider-contract integration

**Given** fixture mode and the same valid selection on repeated runs.\
**When** offers are requested.\
**Then** exact named fixture cases return their same bounded ordered set. Another valid fixture-mode selection returns the same selection-bound demonstration option per requested collection on repeated discovery; quote/outcome data remain server-trusted, no live provider or network client is invoked, and no live credential is required.

### AT-OFFER-02 — Show sufficient offer context

**Trace:** `US-12` AC2; `FR-22`\
**Source / planned layers:** Fixture/default; browser acceptance

**Given** a valid selection with matching fixture offers.\
**When** the offers are displayed.\
**Then** each shows collection, acquisition time, source identifier, and usable spatial context; any catalogue thumbnail is visibly distinct from the fulfilled result preview.

### AT-OFFER-03 — Keep Available data as the safe fallback

**Trace:** `US-12` AC3; `US-11` AC4; `FR-02`; `FR-22`\
**Source / planned layers:** Fixture/default; browser and integration

**Given** a valid fixture selection whose deterministic outcome has multiple offers or whose explicit exact fixture case has no offers.\
**When** the offer search completes.\
**Then** multiple options render the Available data review and the explicit no-offer result renders a clear no-data state; neither path creates an order or investigation. A valid unmatched request gets one server-generated option per requested collection, so one collection redirects directly to Purchase data and two remain reviewable.

### AT-OFFER-04 — Keep the live catalogue check bounded and opt-in

**Trace:** `US-12` AC1; `FR-07`; `FR-22`; `QR-04`\
**Source / current layers:** Implemented offline HTTP-adapter contract; one explicitly authorised live OAuth/catalogue check

**Given** an accepted live selection.\
**When** a bounded catalogue search is requested.\
**Then** the provider contract receives the AOI, dates, collection, and limits; a real Copernicus check may prove that contract only when an explicit live-test configuration is enabled.

`DEV-09D` proves the fixed-endpoint OAuth/catalogue protocol, one-collection scope, fractional-second inclusive dates, a maximum of 512 polygon positions and 64 KiB request body, field projection, offer limit, timeout, bounded response, and sanitised mapping against controlled HTTP responses. Root/item/collection identity, AOI overlap, and both valid STAC 4- and 6-value bounding-box forms are checked before an offer crosses the boundary. The explicitly authorised no-redirect `Category=LiveCopernicus` check then passed `1` test with `0` failures: CDSE accepted OAuth and returned exactly one sanitised offer for the named bounded request in `823 ms`; the complete command took `1.3023 s`. This is real catalogue evidence only, not preview, Process API, order, Worker/Web, or persisted-provenance evidence.

### AT-CHK-01 — Make Purchase data explicitly fixture-backed

**Trace:** `US-11` AC2; `FR-20`; `QR-12`\
**Source / planned layers:** Fixture/default; browser acceptance

**Given** a valid selection with one exact or server-generated fixture demonstration offer.\
**When** the user opens Purchase data.\
**Then** the AOI, date range, option, quote, and the single notice `This is a fixture demonstration. No real payment is taken. Confirming creates a demonstration order.` are visible; no payment-provider request is made. Its fixed Back action returns to New data request rather than re-entering a direct-purchase redirect loop.

### AT-CHK-02 — Create exactly one order and queued investigation on confirmation

**Trace:** `US-11` AC3; `FR-03`; `FR-04`\
**Source / planned layers:** Fixture/default; persistence and worker integration

**Given** a valid selection and selected available offer.\
**When** the owner confirms purchase, including a repeated submission attempt.\
**Then** one linked order and one investigation in `queued` exist with the rediscovered immutable offer snapshot; no duplicate logical order or job is created; and the confirmation response opens the protected detail of the same order. The scoped index remains available.

### AT-CHK-03 — Leave Purchase data without creating work

**Trace:** `US-11` AC5; `FR-03`\
**Source / planned layers:** Fixture/default; browser and integration

**Given** a user has opened Purchase data but has not confirmed.\
**When** the user cancels or leaves the flow.\
**Then** no order and no investigation are created.

## Investigation lifecycle and fixtures

### AT-LIFE-01 — Persist valid lifecycle transitions and safe progress

**Trace:** `US-05` AC1; `FR-04`; `FR-09`; `QR-10`\
**Source / planned layers:** Fixture/default; state-machine domain and worker integration

**Given** a queued owned investigation and a deterministic worker outcome.\
**When** the worker advances it through permitted lifecycle states.\
**Then** order/investigation status, timestamps, and latest safe message persist; the correlated operational record contains source mode, outcome/error category, and available timing fields.

### AT-LIFE-02 — Render terminal states accurately and keep them terminal

**Trace:** `US-05` AC2; `US-11` AC6; `FR-04`; `FR-09`\
**Source / planned layers:** Fixture/default; domain and browser acceptance

**Given** an investigation that becomes `succeeded`, `no_data`, or `failed`.\
**When** its owner views the order and a later transition is attempted.\
**Then** the terminal state and final outcome are visible, it is never presented as still running, and it cannot silently return to a running state.

### AT-LIFE-03 — Return safe not-found for unknown or unowned records

**Trace:** `US-05` AC3; `FR-09`; `QR-14`\
**Source / planned layers:** Fixture/default; persistence authorisation integration

**Given** an unknown identifier or a record not owned by the requester.\
**When** the order or investigation is requested.\
**Then** the response is safely not-found without disclosing unrelated data.

### AT-FIX-01 — Repeat the same fixture acquisition deterministically

**Trace:** `US-03` AC1; `FR-05`; `QR-05`\
**Source / planned layers:** Fixture/default; component and worker integration

**Given** fixture mode and the same valid request.\
**When** the acquisition is run repeatedly.\
**Then** the same fixture identity and expected result summary are returned each time.

### AT-FIX-02 — Keep fixture runs offline and clearly labelled

**Trace:** `US-03` AC2-3; `FR-05`; `FR-10`; `QR-03`; `QR-11`\
**Source / planned layers:** Fixture/default; component, worker, and browser acceptance

**Given** fixture mode and a guard that fails if a live/network client is invoked.\
**When** the fixture investigation is fulfilled and displayed.\
**Then** no live credential or network call is used and the result is visibly labelled fixture or simulated data.

## Controlled live-provider outcomes

### AT-LIVE-01 — Acquire selected live data only through the enabled server-side adapter

**Trace:** `US-04` AC1; `FR-06`; `FR-08`; `QR-04`\
**Source / current and planned layers:** Controlled HTTP/provider contract; separate live OAuth/catalogue and Process-preview checks; synthetic-provider persistence seam; confirmed-order forwarding and application composition still planned

**Given** an enabled live policy, valid server-side configuration, and a confirmed bounded selected offer.\
**When** fulfilment starts.\
**Then** the selected offer is passed to the provider adapter and its source identifier and metadata are persisted; a real provider check is opt-in only.

**Offline AOI boundary (catalogue and Process).** For an otherwise valid request, count the closing position in the exterior ring. With 511 distinct positions plus closure, the recorded request must contain all 512 positions in order. With 512 distinct positions plus closure, return `RequestRejected` before any HTTP request, including token acquisition. Use a matching synthetic offer for Process and never store a preview on rejection.

`DEV-09D` proves the adapter's bounded OAuth/catalogue request and sanitised offer mapping against controlled HTTP responses, and one explicit live check proves that CDSE accepted OAuth and returned one sanitised offer. `DEV-09E` fixes discovery to IW/DV/HIGH and proves that a trusted selected offer alone can drive a bounded Process request whose returned product identifier/exact time and valid-pixel marker must match before storage. The separately gated live preview check exercised that selected-offer path. `DEV-09F-A` adds a separate unregistered applicator: it accepts only a tracked order and matching persisted selection, reconstructs AOI/date/offer/bounds internally after linkage and policy checks, and copies persisted provenance from the immutable selected offer. `DEV-09F-B` proves that the exact legacy operational schema can be guardedly adopted and evolved to store that source-specific live shape without losing seeded fixture rows. Its disposable-PostGIS evidence still uses manually prepared data rather than a confirmed customer order or real CDSE outcome, so this scenario remains incomplete.

`DEV-09F-C` adds the next unregistered persistence boundary: a confirmed live order is claimed from persisted `Queued/live` state with `FOR UPDATE SKIP LOCKED`, committed as `Acquiring`, then reloaded with its selection and lifecycle events before the controlled provider is called. Five sequential disposable-PostGIS tests prove one success/replay, concurrent claim exclusion, no-data, a closed failure, and no provider replay after an untyped post-claim exception. This is controlled-worker evidence only: no application route can yet forward a customer order into this boundary, and no real provider call or customer presentation occurred.

### AT-LIVE-02 — Store and display a safe preview with provenance

**Trace:** `US-04` AC2; `FR-21`\
**Source / current and planned layers:** Controlled Process/storage contract and one live preview check; synthetic-provider persistence seam; customer presentation and browser acceptance still planned

**Given** a provider outcome with a renderable image or preview.\
**When** the acquisition succeeds.\
**Then** a clipped/rendered preview reference, provenance, and acquisition time are stored and shown without exposing an internal file-system path or credentials.

`DEV-09E` proves strict TAR, exact selected-source/time metadata, positive valid-pixel evidence, exact 256×256 output, and pre-publication canonical CRC/IDAT/zlib PNG validation before the app-managed store returns a random `preview://v1/...` reference rather than a path. The focused provider/process/storage suite passed `97`; the separately gated final live check stored and reread a canonical 256×256 PNG of `28,668` bytes in `1,120 ms`, then deleted its temporary store. `DEV-09F-A` then proves that a synthetic valid success can advance an acquiring tracked live investigation through Processing to Succeeded and round-trip the opaque reference, selected-offer source/time, fixed non-detection summary, and null fixture marker set in disposable PostGIS. `DEV-09F-B` adds the migration/adoption proof for those null fields, including fixture-row preservation and unsafe-down refusal. `DEV-09F-D` adds protected source-aware presentation for that persisted shape: Buyer-own and same-organisation Analyst receive the safe live provenance/timing/non-detection context, no fixture markers or labels, and no opaque result/reference value. A separate unregistered private staging-retention seam now exists, but no live filesystem store is composed into the preview route; it therefore remains the safe fixture-provider `404`. It does not re-read preview content, prove deterministic result-ID derivation, persist the earlier real CDSE preview, enable a live customer order, or prove an automatic/production database upgrade.

### AT-LIVE-03 — Treat no matching product as `no_data`

**Trace:** `US-04` AC3; `FR-04`; `QR-08`\
**Source / planned layers:** Controlled fake-provider contract; worker integration

**Given** a valid bounded live request whose provider outcome is no matching product.\
**When** processing ends.\
**Then** the investigation reaches `no_data` with a clear non-system-error explanation.

`DEV-09E` proves the unregistered adapter returns typed no-data only from a valid `200` Process archive whose projected metadata contains no products or reports no valid rendered pixels, without invoking preview storage. The undocumented `204` response fails closed as malformed. `DEV-09F-A` proves the unregistered persistence-only processor maps typed no-data to the existing terminal lifecycle without contacting Web/Worker composition. Confirmed-order forwarding and application registration remain incomplete.

`DEV-09F-C` proves the same typed no-data outcome after a durable queued-to-acquiring claim and fresh order/selection reload, with no duplicate provider call on later delivery. The transaction is still unregistered, so application forwarding and customer presentation remain incomplete.

### AT-LIVE-04 — Normalise failures and redact sensitive values

**Trace:** `US-04` AC4; safe-classification portion of `FR-11`; `FR-15`; `QR-08`\
**Source / planned layers:** Controlled fake-provider outcome matrix; worker and redaction integration

**Given** controlled unavailable, rejected, timeout, authentication/configuration, rate-limit, or malformed-response outcomes containing seeded secret-like values.\
**When** the job ends.\
**Then** it has a meaningful terminal failure category and safe actionable message, while the seeded secret-like values do not appear in user, operational, or log output.

`DEV-09D` adds offline HTTP-status, malformed/oversized-response, timeout, cancellation, token/source-identifier character, cached-token invalidation, response-identity/spatial, and credential-sentinel coverage at the adapter boundary. Token-endpoint `400` is classified as authentication/configuration; a catalogue `401`/`403` invalidates only the rejected cached token. `DEV-09E` extends the same closed boundary to Process status/type/size failures, unexpected successful statuses, unsafe/missing/extra/duplicate/declared-oversize TAR members, malformed or mismatched source/time/valid-pixel metadata, strict PNG/store rejection, store unavailability, timeout, caller cancellation, and Process `401`/`403` token invalidation. `DEV-09F-A` applies closed provider failures through the established allow-listed diagnostic recorder and maps malformed success metadata to the safe malformed-response path; unsafe raw success values are not persisted. The bridge remains unregistered, and neither authorised live run emitted a credential, token, source identifier, raw payload, local path, or retained preview.

`DEV-09F-C` adds a controlled-worker proof that a typed closed failure reaches its terminal safe category/code after the durable claim. It also proves an untyped post-claim exception is not retried automatically, leaving `Acquiring` for the later quarantine/recovery policy rather than duplicating a provider effect.

### AT-RETRY-01 — Retry only defined transient live failures on a bounded schedule

**Trace:** `US-06` AC1–AC3; `FR-11`; `FR-12`; `QR-09`; `QR-10`\\
**Source / implemented local layers:** Investigation domain; closed diagnostic policy; unregistered confirmed-live worker; guarded operational migration

**Given** an acquiring confirmed-live investigation and the explicit policy of at most two retries with a 30-second initial delay.\\
**When** the provider returns `ProviderUnavailable`, `RequestTimedOut`, or `RateLimited`.\\
**Then** the investigation returns to `Queued` with an allow-listed category/code, a durable retry count, and a due instant of 30 seconds and then 60 seconds; the claim path cannot contact the provider before that instant. A third such failure is terminal. `RequestRejected`, authentication/configuration, and malformed-response failures are terminal immediately.

`P1-01` proves the policy and retry transition with deterministic clocks, including the exact 30/60-second schedule, the transient allow-list, non-retryable refusal, exhaustion, safe diagnostic fields, and preserved initial acquisition timestamp. The controlled PostGIS worker test exercises three due deliveries and proves two scheduled retries, no early claim, one final safe failure, and no duplicate final effect. Its migration test refuses a downgrade once retry state exists. The worker is still unregistered from Web/Worker application composition; it does not activate a customer live queue or a real provider retry.

### AT-RET-01 — Retain final previews while expiring only stale private staging files

**Trace:** `US-10` AC1–AC3; `FR-17`; `QR-09`; `QR-10`\
**Source / implemented local layers:** Filesystem preview store; injected retention policy; unregistered recurring worker/cycle; guarded operational migration

**Given** a private preview-store root containing an exact stale `.preview-{guid}.tmp` staging file, a newer staging file, an unknown file, and a published opaque preview.\
**When** the configured 24-hour retention cutoff is swept.\
**Then** only the stale exact staging file is eligible for deletion; the published preview and all other entries remain. A reparse-point candidate is never followed or deleted.

**Given** the cleanup store returns an I/O or access failure.\
**When** the retention cycle completes.\
**Then** it persists a separate fixed `cleanup_failed` audit without a path, reference, or exception text, and it does not change a successful investigation or its result. The cycle uses a one-hour policy interval but neither it nor the preview filesystem store is registered into the current Web/Worker application composition.

### AT-LIVE-05 — Block a live request when policy disables live mode

**Trace:** `US-04` AC5; `QR-03`\
**Source / planned layers:** Fixture/default; fake-provider guard

**Given** an active source policy with live acquisition disabled.\
**When** a live request is attempted.\
**Then** the provider is not contacted and the platform safely reports that live acquisition is unavailable.

## Results and simulated map markers

### AT-RES-01 — Show completed-result provenance and timing to its owner

**Trace:** `US-07` AC1; `FR-08`; `FR-09`; `FR-10`\
**Source / planned layers:** Fixture/default; result integration and browser acceptance

**Given** a successful investigation owned by the current user.\
**When** the owner opens it.\
**Then** the AOI, date range, source mode, selected product details, final status, elapsed processing time, and provenance are visible.

### AT-RES-02 — Present previews safely and never imply a detection conclusion

**Trace:** `US-07` AC2-3; `FR-10`; `FR-21`; `QR-11`\
**Source / planned layers:** Fixture/default; browser acceptance

**Given** a successful result with a preview and simulated processing summary.\
**When** its owner opens the result.\
**Then** the preview is available on or alongside the map without internal paths or credentials, and the summary is explicitly simulated rather than a vessel-detection conclusion.

## Operational usability review

### AT-REV-01 — Record a terminal organisation delivery as an operational usability check

**Trace:** `US-13` AC1–AC3; `FR-23`; `QR-01`; `QR-12`; `QR-14`\
**Source / implemented layers:** Fixture/default domain and protected Web contracts; disposable-PostGIS service and protected HTTP integration

**Given** Analyst A opens a terminal order in their organisation.\
**When** the analyst reviews its safe provenance, fulfilment timeline, available preview, and any safe failure category/message, then records `Usable` or `Requires follow-up`.\
**Then** exactly one separate immutable review stores the trusted reviewer identity, UTC timestamp, and chosen status without changing the acquisition result. Authorised users can see the status as an operational usability check, while Buyer and Operator cannot submit it and the UI does not present it as scientific detection evidence.

### AT-MAP-01 — Render known fixture markers in map context

**Trace:** `US-14` AC1; `FR-24`; `QR-15`\
**Source / planned layers:** Fixture/default; map contract and browser acceptance

**Given** an authorised user opens an eligible fixture result with known marker coordinates.\
**When** the result map loads.\
**Then** the expected markers appear at those coordinates in the result context.

### AT-MAP-02 — Label markers as simulated and never as detections

**Trace:** `US-14` AC2; `FR-24`; `QR-11`; `QR-15`\
**Source / planned layers:** Fixture/default; browser acceptance

**Given** simulated markers are displayed.\
**When** the user views their legend, label, or popup.\
**Then** they are labelled simulated/demo markers and are not called detected vessels or dark vessels.

A keyboard user can focus each distinctly labelled simulated marker, open its popup with Enter or Space, dismiss it with Escape and move on to attribution. A tile failure preserves the marker context.

### AT-MAP-03 — Do not fabricate live detection markers

**Trace:** `US-14` AC3; `FR-24`; `QR-11`\
**Source / planned layers:** Controlled fake-provider/live-result contract; browser acceptance

**Given** a live result without a validated detection source.\
**When** it is displayed.\
**Then** no marker is fabricated or presented as a real detection.

`DEV-09F-D` proves this presentation boundary through ordinary protected HTTP and fresh disposable-PostGIS tests: a synthetic persisted live result gets a live scope notice rather than the fixture marker map, while Buyer-own and same-organisation Analyst access remains authorised and an unowned Buyer receives the same safe `404`.

## Safe operations and quality guards

### AT-OPS-01 — Expose correlated operational information only to an authorised operator

**Trace:** `US-09` AC1; `FR-14`; `QR-10`; `QR-14`\
**Source / implemented layers:** Fixture lifecycle/domain; real PostGIS operational-record integration; protected Razor Pages HTTP route

**Given** an investigation with lifecycle activity and an operator-authorised user.\
**When** the operator reviews its operational record.\
**Then** the opaque correlation identifier, lifecycle timestamps/state, source mode, and relevant failure category/code are visible; an unauthorised requester is denied and customer/order/selection/result data is absent.

### AT-OPS-02 — Redact secrets from diagnostic output

**Trace:** `US-09` AC2; `FR-15`; `QR-06`\
**Source / implemented layers:** Fixture/default controlled diagnostic boundary and captured structured log; real PostGIS operator-record integration; protected Razor Pages HTTP route

**Given** a controlled diagnostic input with the inert secret-like sentinel and token-/configuration-like values.\
**When** it is recorded through the diagnostic boundary or displayed to an authorised operator.\
**Then** the captured structured log, durable operator record, serialised projection, and rendered message contain only the normalised allow-listed category/code/text and omit all seeded sensitive values; unknown diagnostic kinds use a fixed generic fallback.

### AT-OPS-03 — Report application and dependency health separately

**Trace:** `US-09` AC3; `FR-16`\
**Source / implemented local layers:** Worker-host fixture/default; real PostGIS heartbeat/readiness integration; anonymous safe Web health routes

**Given** a running application with a missing, stale, or unavailable worker dependency.\
**When** health or readiness is requested.\
**Then** `/health/live` remains a successful Web-process response while `/health/ready` reports the `database` and `worker` dependency status separately and returns `503` until both are healthy. The response contains only fixed status strings. Fixture/live-disabled mode does not contact a provider; live-provider availability remains `DEV-09` work.

**Contract evidence (`QA-API-01`):** The [static OpenAPI description](../contracts/operational-health.openapi.json) is compared with the real Web endpoints using anonymous fixture HTTP and deterministic readiness checks. This protects the JSON response shape and status codes, but does not replace the real PostGIS tests.

### AT-OPS-04 — Preserve measured lifecycle timing without inventing fixture performance

**Trace:** `US-09`; `QR-10`; `FR-13` evidence support\
**Source / implemented local layers:** Live-worker outcome component; domain evidence record; guarded PostGIS migration; protected performance report

**Given** a controlled live investigation with a persisted `Queued` lifecycle event that is later durably claimed as `Acquiring`.\
**When** the provider outcome reaches a terminal state.\
**Then** the evidence record retains the observed queue age, provider acquisition duration where measured, source/state, and the durable automatic-retry count when the policy-enabled live seam reaches a terminal outcome. Fixture flows retain unavailable timings, and missing lifecycle history stays unavailable rather than being estimated. The protected report applies the existing Buyer-own/Analyst-same-organisation visibility boundary; it is local/synthetic evidence, not a benchmark or deployed metric sink.

### AT-CTL-01 — Keep core behaviour controllable and bounded in offline tests

**Trace:** `QR-02`; `QR-09`\
**Source / planned layers:** Fixture/default; architecture/component guard

**Given** a test harness with deterministic clock, identifier, provider, scheduler, and storage boundaries.\
**When** lifecycle, deadline, concurrency/rate policy, and duplicate-delivery behaviours are exercised.\
**Then** the outcomes are deterministic and no uncontrolled clock, public network, or duplicate final effect is required. The `P1-01` retry seam uses the deterministic clock and a closed policy; it remains unregistered from normal application composition.

### AT-CFG-01 — Keep live configuration external and unavailable when incomplete

**Trace:** `FR-15`; `QR-06`\
**Source / current layers:** Configuration/repository guard; fixture/default; offline OAuth/catalogue/Process/storage adapter tests

**Given** live credentials are absent or a seeded secret-like value appears in a test input.\
**When** live acquisition is evaluated and tracked source/output is inspected.\
**Then** live mode is safely unavailable, no real secret is committed, and the seeded value is absent from visible output.

The owner-created OAuth values exist only in the local Worker User Secrets store and remain outside the repository and evidence. The catalogue and preview live checks each skip unless their separate gate is enabled and the host receives complete local configuration. Their authorised output contained no credential, token, source identifier, raw payload, or local storage path. The preview check used and removed a temporary store; the image was not committed.

### AT-POL-01 — Enforce the default offline test policy and P0 coverage inventory

**Trace:** `QR-01`; `QR-03`; `QR-05`; `QR-07`\
**Source / planned layers:** Test-harness/documentation guard

**Given** the default test command and the versioned fixture manifest.\
**When** the test inventory is reviewed or later executed.\
**Then** every P0 functional requirement has a catalogue route, fixtures are deterministic and safe, and live mode cannot be selected accidentally.

### DV-DEP-01 — Verify a reproducible fixture deployment

**Trace:** `QR-13`\
**Source / layers:** Local Compose predeployment smoke plus planned Phase 3 Hetzner verification; not a unit test

**Given** the approved deployment configuration and a powered-on Hetzner environment.\
**When** the fixture-mode stack is deployed, verified, stopped, and restarted using the documented procedure.\
**Then** the recorded checklist proves the procedure, health checks, and safe shutdown/startup result without exposing secrets.

`DEV-11A` now provides partial local and hosted-CI evidence: a fresh isolated Compose project built separate Web, Worker, PostGIS, and one-shot Migrator images; enforced application image size/non-root/no-SDK gates; applied the migration twice; returned healthy liveness/readiness; and kept Worker/PostGIS running through a Web-only restart. PR `#39` revision `b912426` passed the same disposable contract in its independent `Containerize` job. This does not pass `DV-DEP-01`: registry/digest, powered-on Hetzner, TLS/firewall/DNS/secrets, persistent backup/restore, rollback/recovery, remote stop/start, and the complete fixture browser workflow remain unproven.

## Catalogue review result

The original 42 scenarios and the additional scenarios for changes 002, 003 and 004 cover the P0 story acceptance criteria, including authentication, map-first navigation, denial, invalid input, no offer, `no_data`, failure, and simulated-marker paths. They remain deliberately technology-neutral. Foundation tests now provide partial evidence for server-side GeoJSON shape, structural WGS84 rings, unambiguous dates, requested collections, the fixture-only source policy, authentication/session claims, and the fixture processor. They also provide real-PostGIS evidence for a fresh `text[]`/source-mode/AOI round trip, geographic topology/area validation, trusted authenticated selection creation, safe no-write paths, resource filtering, and persisted review-route map HTML.

The ordinary HTTP proof still complements—not replaces—the durable database result: malformed and over-limit posts make zero recording-service calls, valid Buyer/Analyst posts carry trusted identity, and the authorised review route renders a narrow read-only AOI-map contract or safe fallback. The input map retains a labelled GeoJSON keyboard alternative and now mirrors the configured 31-inclusive-day policy before opening review. `UX-02` adds the shared shell and safe navigation contracts. Those local contracts do not prove browser keyboard or assistive-technology execution, responsive visual layout, contrast, tile availability, or full `AT-UX-04`; the small end-to-end browser suite remains `DEV-10`. `DEV-04` keeps the exact embedded semantic matcher and adds a fixture-only demonstration wrapper whose deterministic selection-bound options are derived only after exact lookup misses; explicit no-offer and invalid/live cases remain closed. `DEV-05` retains the protected checkout path and rediscovery boundary: valid GET has no durable side effect, confirmation creates one queued order/investigation, and unavailable/invisible paths create neither record. `DEV-06` and `DEV-07` retain terminal/provenance and marker boundaries; generated arbitrary-AOI demonstration options intentionally use `outcome-no-data` and do not reuse the fixed Denmark success preview/markers. `DEV-09D`/`DEV-09E` prove bounded catalogue discovery and one rendered Sentinel-1 Process/storage path behind an unregistered adapter, including one 256×256 live preview whose temporary file was removed. `DEV-09F-A` adds only a synthetic-provider, persistence-only order/selection/lifecycle seam with safe live-result metadata. `DEV-09F-B` adds exact-baseline operational migration/adoption compatibility in a separate disposable database. Together they do not prove confirmed customer-order forwarding, Worker/Web composition, persistence of the real CDSE preview, live result presentation, automatic or production schema upgrade, deployment, native download, or Sentinel-2. Formal browser execution and the complete live-provider story remain incomplete.

## Live preview checkout — change 002

[Approved acceptance examples and test input](../changes/002-live-preview-checkout/specs.md#acceptance-examples)

Use controlled responses and a deterministic clock in automated tests. The [existing scenarios](../../verification/acceptance-catalogue.md) remain applicable except for the explicit checkout destination change. These examples specify expected outcomes, with no passing implementation claimed.

| Scenario | Given and action | Observable result |
| --- | --- | --- |
| AT-CHK-04 · FR-02/03/20/22 | Use the linked [Aarhus example](../changes/002-live-preview-checkout/specs.md#aarhus-acceptance-input). Review a trusted live offer and confirm twice. | The offer identifies real imagery and simulated payment. One order and one investigation exist. Both responses lead to the same protected order. My orders can reopen it. Update AT-CHK-02 to match. |
| AT-LIFE-04 · FR-09/25/26 | Keep the order open while its worker advances. Interrupt status retrieval, reconnect, then complete. | Show the latest recorded stage without fabricated percentages. Explain interrupted updates, allow manual refresh and preserve keyboard focus. Completion shows the result and ends refresh. With scripts disabled, a normal reload works. |
| AT-LIVE-06 · FR-06..08/19/21 | Return a matching Sentinel-1 scene with a valid 256 × 256 PNG for the confirmed area. | The open order shows the correct image, AOI, observation time, source, dimensions and byte count. A mismatched identifier or time fails safely. Zero valid pixels yields no usable image. |
| AT-RES-03 · FR-18/21 | An authorised user opens the full preview, downloads it twice and reopens the order. | The inline, full and downloaded PNG bytes match. Only Download PNG requests a file save. No additional provider request, job or order occurs. |
| AT-RES-04 · FR-15/18 | Request each status and image URL directly as an anonymous visitor, another Buyer, a different organisation’s Analyst or an operator. Also test the owning Buyer and same-organisation Analyst. | Only the two authorised roles receive content. Denials disclose no record details, storage paths, credentials or provider references. |
| AT-RES-05 · FR-04/09/10/21 | Exercise generated fixture NoData, live no-data, provider failure, cancellation where supported, and missing stored PNG separately. | Explain the actual cause and next step below. Show no broken image or unusable download. Refresh never starts a replacement acquisition. |
| AT-CHK-05 · FR-02/05/10 | Set the area limit to 25 km² and test just below, exactly at and just above it with otherwise eligible inputs. Repeat with a different configured limit. | Accept up to and including the configured limit. Above it show the current maximum and correction guidance. No provider work on rejection. Fixtures remain offline. |

## Two-click selection — change 003

[Approved criteria](../changes/003-rectangle-selection/specs.md). Trace to US-01 AC1–5, US-15 AC7–8, FR-01, FR-02, FR-19, FR-26 and QR-17. Extend AT-UX-05 completion to include the generated four-corner area.

### AT-RECT-01 — Choose a square in two clicks

Given Rectangle with Keep square on, click map pixel (100,100). No purchase action is available. Move to (190,160) and click. The preview and committed draft both have corners (100,100), (160,100), (160,160), (100,160). A third click changes nothing. Repeat towards the upper left with (10,40) and expect the opposite corner at (40,40). With Keep square off, (190,160) remains the opposite corner. No provider search or order occurs on drawing.

### AT-RECT-02 — Recover without losing request details

Given an anchor at (100,100), try (100,100), (100,130) and (130,100). Each leaves the first corner available, explains how to retry and creates no area. Cancel, switch to Polygon and verify the original three-point and fourth-point behaviour. Remove a completed rectangle and verify dates and collection survive. Apply AT-SEL-02/03 to a rectangle over the configured maximum. Show the maximum and preserve other fields with no selection, search, order or job.

### AT-RECT-03 — Review the same footprint

In fixture mode use Rectangle unlocked with longitude/latitude pairs (4.0210,51.9760) and (4.0842,51.9371) in either order. Expect those corners plus (4.0210,51.9371) and (4.0842,51.9760), with the first repeated to close the ring. Review shows the same area. Only explicit Continue saves the selection. Verify the same footprint via keyboard and labelled GeoJSON with JavaScript disabled (AT-UX-03). Check narrow touch and desktop layouts for unobscured corners, visible focus and announced drawing state.

## Saved scene viewer — change 004

### AT-VIEW-01 — Show the saved observation

Given an authorised stored live preview, both pages show bounds centre when available, Sentinel-1, UTC, size, attribution and unchanged view/download actions. Absent or inaccessible files expose no viewer. Fixture labels stay distinct.

### AT-VIEW-02 — Inspect locally

With the image loaded, zoom to 4×, pan, recenter at 4× and return to fit. Check limits, keyboard and touch. Observe no new request. Without scripts retain image and links.

## Sentinel-2 preview scenarios — change 005

[Approved specification](../changes/005-sentinel-2-preview/specs.md). Use deterministic synthetic inputs for all scenarios.

| ID | Given and action | Observable outcome |
| --- | --- | --- |
| AT-S2-01 | In a controlled live-mode test host, switch from Radar to True colour after drawing a rectangle. Repeat with keyboard GeoJSON. Submit both collections, a disabled collection or an oversized area. | Area and dates survive switching. No search until explicit submission. Invalid posts create no selection, search, order or job. Existing two-collection fixture case still works offline. |
| AT-S2-02 | Request optical offers for 9 September through 9 October 2024. Return five synthetic tiles with cloud estimates 0%, 15%, 100%, unknown and 52%. Repeat with empty results and a timeout. | Bounded optical-only request. Preserve order and unknown values. Explain tile uncertainty. Five offers, then no checkout for empty results, then a distinct safe error. No fallback search. |
| AT-S2-03 | Alter the collection or scene between review and confirmation. Then confirm a fresh valid offer twice. | Reject the changed offer without writes. Valid replay returns one order, one investigation and immutable scene details including cloud context. |
| AT-S2-04 | Give the Worker a known RGB patch, one uncovered pixel and an opaque cloudy pixel. Repeat with an entirely empty mask, wrong ID, wrong acquisition time, mixed contributors, invalid PNG or excessive bytes. | Red and blue remain distinct and in the right order. Gaps are transparent. Cloud alone does not erase pixels. Empty coverage yields NoData. Invalid cases fail with no published image. |
| AT-S2-05 | Follow a synthetic optical order through automatic completion. Restart and reopen it. Inspect the result, zoom, recenter and download twice. Repeat with scripts disabled and a historical radar order. | Sensor labels and UTC survive reopening. Original PNG bytes match on every read. No provider traffic during review. Control checks apply with scripts, image and links work without them. Radar retains its own wording. |
| AT-S2-06 | Request each protected route as owner, another Buyer, same-organisation Analyst, outside Analyst, Operator and anonymous visitor. | Only owner and same-organisation Analyst receive customer content. Denials disclose no image, metadata or storage location. |

## Saved image controls — change 006

[Saved image controls](../changes/006-scene-viewer-controls/specs.md) extend AT-VIEW-02 on order and result pages.

- **AT-VIEW-03** · At fit, check that Recenter and Reset view are disabled. Zoom to 2×. Only Reset view becomes available of those two buttons. Drag left and up. Recenter becomes available. Release outside the frame and move back without dragging. Recenter restores the middle at 2× and disables itself. At 4× repeat with the arrow keys and a touch swipe. Reset view restores the complete 1× image.
- **AT-VIEW-04** · Resize while centred and after panning. Verify the same image point remains at the centre to within one CSS pixel at the new size. Check narrow layouts, cancelled drags, keyboard controls, opening without scripts and automatic completion. All controls operate locally. Downloaded bytes match the saved PNG.

## Deployment — change 007

[Change 007](../changes/007-deployment/specs.md) expands DV-DEP-01 for QR-13 and QR-16. The numbered cases correspond to the seven criteria. Remote evidence remains open.

| Case | Exercise | Expected evidence |
| --- | --- | --- |
| DEP-01 | Run CD on main with the defaults. Test a different branch, stale main, explicit deployment, a failed push, missing receipt and an invalid digest. | Delivery requires no typed input and verifies the dispatched revision. Only an explicit, verified deployment may start the exact images without a host build. |
| DEP-02 | Migrate fresh databases, insert a synthetic account, role and order, repeat, then try an incompatible copy. | No automatic users. Data survives the repeat. Incompatible state stops safely. |
| DEP-03 | Create an individual account privately with an explicit organization and role. Reject duplicate accounts, invalid roles and wrong passwords. Sign in after restart. Attempt public registration and anonymous and cross-organization reads. | Owner sees saved results. Unauthorized access and public registration fail. |
| DEP-04 | Check HTTP, HTTPS, cookies, spoofed forwarding, ports and missing secrets. | HTTPS redirect, secure cookie, limited access, safe failure and redacted logs. |
| DEP-05 | Complete a fixture order. Stop the worker beyond the heartbeat limit, interrupt database access, recover and restart. | Readiness fails on each fault. Recovery restores readiness and access to the same order. |
| DEP-06 | Restore isolated backups, simulate an unsuccessful upgrade and recover. | Compatible versions and keys, verified user access and saved result, measured recovery time. |
| DEP-07 | Review verification records against the deployed release. | Each check names its environment, revision, outcome and limitations without secrets. |
