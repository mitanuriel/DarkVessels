# DarkVessels — Security, UI Flow, and Operational Design

**Status:** Approved direction at Gate A on 2 November 2026; implementation remains incremental\
**Tasks:** `ARC-05`, `ARC-06`, `ARC-07`\
**Purpose:** Keep the web workflow, security boundary, and DevOps evidence small enough for a solo project while preserving the validated P0 behaviour.

**Related documents:** [product specification](../../specs/active/specs.md) · [minimal domain/lifecycle design](minimal-domain-and-lifecycle.md) · [map-first web experience](../../specs/active/map-first-web-experience.md) · [test strategy](../testing/test-strategy.md)

## Authentication, roles, and ownership

Use ASP.NET Core Identity with cookie authentication and seeded demonstrator accounts. In an explicitly enabled seeded-fixture profile only, an unauthenticated visitor may create a Buyer-only demonstration account with a server-generated private organisation identifier. Session cookies remain the default; login and registration may explicitly request a bounded persistent ticket, and authenticated navigation provides POST-only sign-out. Identity stores password hashes rather than plaintext credentials. P0 still excludes production/open registration, email verification, password recovery, lockout, organisation invitations/approval, SSO, and external identity providers.

| Role | P0 capabilities | Explicit denial |
| --- | --- | --- |
| Buyer | Sign in, create a bounded selection, review offers, complete simulated checkout, see own order/result. | Other buyer records, analyst-wide views, operations diagnostics. |
| Maritime analyst | Same selection flow; view all customer-facing records in the same organisation. | Other organisations' records and platform-operator functions. |
| Platform operator | View redacted cross-organisation operations diagnostics and health. | Customer AOIs, previews, full result detail, or source-result mutation by default. |

Server-side resource checks use the persisted record, not just hidden controls:

```text
Buyer            -> record.OwnerUserId == currentUser.Id
Maritime analyst -> record.OrganisationId == currentUser.OrganisationId
Platform operator -> safe operations/health projection only
```

The operator projection exposes only correlation ID, lifecycle timestamp/state, source mode, outcome/error category, configured limits, and safe message. `DEV-08A` implements the correlated lifecycle portion. `DEV-08B` adds a controlled diagnostic-redaction boundary: transient raw input is dropped, a closed server-side diagnostic kind maps to an allow-listed category/code/message, and an unknown kind receives one fixed fallback. `DEV-08C` adds a separate Worker heartbeat plus safe Web liveness/readiness routes; it does not expand operator data access or make a provider/deployment claim.

The registration exception is deliberately narrower than an organisation onboarding system: the browser sends only display name, user ID, password, and password confirmation. The server creates an `ApplicationUser`, assigns only `Buyer`, and generates a fresh `demo-org-*` organisation identifier. A visitor cannot select a role, nominate an existing organisation, become an Analyst/Operator, or obtain cross-user visibility through this route. When the registration policy is disabled, the page is absent and returns a safe not-found response. A configuration that attempts to enable it without seeded fixture identity or fixture source mode fails at application startup rather than silently widening the route.

### Current implementation evidence

The first web slice now uses ASP.NET Core Identity with a cookie session, fixture-role seeding in the test host, an antiforgery-protected sign-in form, and a separately gated fixture-demo registration form. The registration service uses the scoped Identity transaction, server-generates the private organisation identifier, and assigns exactly Buyer; only after that service returns success does the Razor Page sign the user in and redirect to the protected selection route. Duplicate, invalid, disabled, and already-authenticated cases create no extra identity/session. Buyer and maritime-analyst sessions may reach the protected selection form; an operator is redirected to a safe access-denied page. A server-side factory translates exactly one authenticated identity and its single required user, organisation, and canonical role claims into the domain `RequestingUser`; the form and creation boundary derive ownership from that context rather than request input or raw page-level values. The composition root also accepts only `SourcePolicy:Mode=Fixture` with `SourcePolicy:LiveEnabled=false` and snapshots the canonical `fixture` label server-side; it does not expose a browser toggle or enable a live path. Ordinary Web tests replace the write service with a recording double: they prove invalid posts make zero creation calls and valid Buyer/Analyst posts carry trusted ownership before redirect. The protected `/selections/{id}` review route passes that context to the persisted server-side filter before a read-only AOI-map serializer receives the selection; no map-data endpoint accepts a selection ID. An ordinary test double proves the trusted requester and narrow map contract. A fresh opt-in Web/PostGIS run now proves valid Buyer creation, safe no-write results for self-intersecting and over-area AOIs, Buyer-own and same-organisation analyst persisted review renders, and indistinguishable bare `404` responses for unknown/unowned records. The checkout link appears only after authorised offer discovery; its GET revalidates selection and offer before data-protecting a server-generated confirmation bound to the trusted user/organisation/role. Its antiforgery POST must unprotect and route-match that confirmation before the durable service reauthorises it again. The protected order route applies the Buyer-own/Analyst-same-organisation rule and rejects platform-operator customer access. `DEV-08A` additionally gives only a Platform Operator an opaque `/operations/{correlationId}` detail route. It reads directly from a narrow event projection and renders correlation ID, UTC lifecycle timestamps/state, source mode, failure category, and safe message code; it has no browse/list route and does not materialize a purchase order, selection, offer, result, owner, or organisation. These are local Web/test-host and PostGIS proofs, not a deployed identity configuration, a browser test, raw-diagnostic redaction, health/readiness evidence, or broad operations authorisation; see the [web authentication test runbook](../testing/web-authentication.md).

`DEV-08B` adds an Infrastructure-only `RawDiagnosticInput` boundary for controlled test input. The recorder reads only its closed `DiagnosticKind`, drops raw payload/configuration text rather than attempting to preserve a scrubbed version, maps to an allow-listed failure category/code, resolves a public-safe message from embedded `safe-errors.json`, persists only the safe category/code through the existing lifecycle event, and writes a structured `ILogger` entry with only correlation ID and safe fields. Unknown input uses `diagnostic_details_unavailable`; it is never echoed. The read service resolves any persisted failed category/code through the same fixed diagnostic definitions and catalogue before the operator DTO is produced, so an untrusted stored category or code also becomes the generic fallback. Default tests capture the structured log; real-PostGIS and protected HTTP tests use `TEST_SECRET_SENTINEL_6F2B` plus token-/configuration-like strings and prove their absence from serialised operator data and rendered HTML. This remains controlled local evidence, not a live-provider payload, real credential, deployed log sink, browser, or health/readiness proof.

`DEV-08C` now adds the separate `DarkVessels.Worker` executable and one durable `worker_heartbeats` record per configured worker name. Its `BackgroundService` starts one sequential fixture cycle, refreshes that timestamp only after a completed cycle, and emits a fixed safe warning rather than an exception object if a known database or processing failure prevents the cycle. The Web host uses built-in health checks: liveness filters out all dependencies, while readiness runs a bounded PostGIS connection check and reads the durable heartbeat. The safe response writer publishes only overall plus `database`/`worker` states; default tests prove liveness stays healthy when the intentionally unusable test database makes readiness unavailable, and opt-in PostGIS tests prove fresh, missing, and stale records. This is local test-host/local Worker evidence, not an external-provider, deployed-health, migration, browser, or multi-worker claim.

`P1-04` adds the smallest review boundary that satisfies the operational role without relabelling a result as science: an Analyst-only, antiforgery-protected `/orders/{id}/operational-review` route loads only a same-organisation terminal order. It renders safe selected-offer provenance, lifecycle events, the authorised fixture preview when available, and the existing normalised failure category/message code when relevant. The form accepts only `Usable` or `Requires follow-up`; the service derives reviewer identity from the authenticated `RequestingUser` and UTC time from `TimeProvider`, accepts neither from the browser, and writes one one-to-one `operational_reviews` row. That row cannot modify an investigation/result and a second submission is reported as already recorded. Buyer-visible order status contains the review status but not the reviewer identity; Buyer and Platform Operator cannot enter the route. Default, disposable-PostGIS service, protected HTTP, and guarded-migration tests are local evidence only, not a browser-usability study or scientific/detection claim.

## Configuration and secret policy

Bind validated options once at application startup; application/domain code receives typed policy values instead of reading environment variables directly.

```text
SourcePolicy__Mode=Fixture
SourcePolicy__LiveEnabled=false
DemoRegistration__Enabled=false
Authentication__PersistentLoginDays=30
ConnectionStrings__DarkVessels=...
Worker__Name=fixture-investigation-worker
Worker__PollIntervalSeconds=10
Readiness__WorkerHeartbeatMaximumAgeSeconds=60
Readiness__DatabaseProbeTimeoutSeconds=2
Copernicus__ClientId=...
Copernicus__ClientSecret=...
```

- Commit only safe defaults and `.env.example` documentation; `.env`, local user secrets, and server secrets remain ignored.
- The web application can report `fixture`, `live-disabled`, `not-configured`, or degraded provider state. It must not expose a browser toggle that enables live access.
- Web and worker processes receive live credentials only through their server/test environment when live mode is enabled.
- `DemoRegistration:Enabled` defaults to false and is valid only alongside seeded fixture identity and fixture source mode. It is not an environment selector for production registration.
- `Authentication:PersistentLoginDays` is bounded to `1..90`; it controls only an explicitly requested persistent cookie. Unchecked login/registration remains session-only, and passwords never enter cookie configuration.
- Never log request headers, credential values, raw provider payloads, full connection strings, or local preview paths.
- Every error becomes a normalised category plus safe message code before it reaches a user or durable event record.
- Redaction tests use the inert fixture sentinel `TEST_SECRET_SENTINEL_6F2B`, never a real secret.

**December integration.** The DEV-09 design notes below describe earlier stages. [Web and Worker](../repository-map.md#live-checkout-and-protected-previews) now support configured live checkout with radar and opt-in optical previews. The [private deployment](../thesis/logbook.md#private-automatic-upgrades) remains fixture-only.

`DEV-09B` adds separate non-secret `UserSecretsId` metadata to the local Web and Worker projects. `CopernicusCredentialPresence` accepts configuration values only long enough to calculate a boolean and retains, logs, serialises, and exposes neither value. Both composition roots register the resulting `LiveProviderPolicy`, but preserve `SourcePolicySnapshot.CreateFixtureOnly`; therefore fixture mode remains active and the live provider remains disabled even if local credential-like values are present, while an attempted live source policy still fails before a provider could be constructed. There is no committed client ID/secret, no automatic `.env` loading, no provider endpoint or HTTP client, and no live CI capability.

`DEV-09D` records that dashboard access is resolved and the owner has created a backend OAuth client. Its identifier and secret exist only in the local Worker User Secrets store and are absent from the repository and evidence. The concrete adapter fixes the CDSE identity token and Sentinel Hub catalogue endpoints in server code rather than accepting browser-supplied URLs. Credentials are sent only in the token request body; bearer tokens must match a narrow token character grammar, are cached in memory, attached only to the catalogue request, and invalidated when that request receives `401`/`403`. Token-endpoint `400` is treated as authentication/configuration rather than a customer request error. Token and catalogue responses plus the catalogue request are size-bounded; source identifiers are character-validated; root/item/collection, AOI overlap, and 4-/6-value bounding-box metadata are validated; and raw error bodies are discarded. Only closed diagnostic kinds or sanitised offer metadata cross the adapter boundary. The adapter and HTTP client remain unregistered, fixture configuration remains authoritative, and the explicit live check uses a no-redirect client and is absent from normal CI. In its authorised `Category=LiveCopernicus` run, `1` test passed with `0` failures: CDSE accepted OAuth and returned exactly one sanitised offer in `823 ms` (`1.3023 s` complete command); output contained no credential, token, source identifier, or raw payload.

`DEV-09E` fixes catalogue discovery to IW/DV/HIGH and fixes the Process endpoint, dataset, filters, exact output dimensions, and evalscript in server code; a browser cannot provide an endpoint or script. The evalscript projects only the Sentinel-1 product identifier, exact acquisition time, and a valid-pixel Boolean into `userdata.json` rather than returning the raw scene object. Acquisition requires that the selected offer's UTC day remain in the trusted date range and that its validated bounding box overlap the original AOI. The 2 MiB response boundary accepts only `application/x-tar` with the two exact regular members `default.png` and `userdata.json`; eager/oversized TAR copying, duplicates, paths, links, extras, malformed content, incorrect PNG dimensions, missing valid pixels, or any source/time mismatch are rejected before storage. The local store validates PNG chunk framing/order/types, CRCs, legal RGBA IHDR fields, IDAT/zlib scanlines/filter bytes, and end-of-file on an exclusive bounded handle, then canonically re-encodes only the decoded scanlines so trailing compressed data cannot survive publication. It writes atomically with private Unix permissions beneath an injected server-side root and exposes only a random `preview://v1/...` key. Neither the root nor a file path enters the provider outcome, logs, UI, or evidence. The separately gated final live check used a temporary root and removed it after validating a canonical 256×256, `28,668`-byte preview in `1,120 ms`. The adapter/store remain unregistered and absent from normal CI; no customer order, persistence, Web route, deployment secret, native product, or Sentinel-2 capability is introduced.

`DEV-09F-A` adds a narrow unregistered persistence applicator without adding another external call. A caller cannot supply independent investigation, selected-offer, AOI, dates, or offer metadata: the processor accepts one tracked order and matching persisted selection, reconstructs the request only after linkage/organisation/exact-live/Sentinel-1/date/SRID/topology checks, and uses constructor-injected bounded limits. Different owner IDs remain valid for an Analyst purchasing a same-organisation Buyer selection. Provider failure detail is still reduced to the allow-listed diagnostic path. Success metadata must match the immutable selected offer and approved opaque grammars before the source-specific live factory persists it; the factory fixes the safe non-detection summary and prevents fixture outcome/marker metadata from crossing into live state. The real-database proof uses a synthetic provider and disposable schema. The processor/provider are not registered in Web or Worker, no real credential or CDSE response enters this test, and no customer page, migration, database cross-field constraint, deployment secret, native product, or Sentinel-2 capability is introduced.

The separate Worker executable validates the same fixture-only source policy as the Web host. It records one durable `worker_heartbeats` row per configured worker name only after a processor cycle has contacted and completed its database work; an idle successful cycle is a valid heartbeat, while a failed cycle writes no new timestamp. The configured maximum heartbeat age must be longer than the expected normal poll/processing duration. No hostname, process ID, customer data, payload, exception, configuration value, or unbounded heartbeat history is persisted.

## Lean Razor Pages workflow

```text
Home map shell (/)
  → Create fixture-demo account or sign in
  → /selections/new       draw AOI, select dates and collection(s)
  → /selections/{id}      review validated selection and offers
  → /checkout/{id}        simulated quote and confirm
  → /orders               Buyer-own / Analyst-organisation scoped summaries
  → /orders/{id}          queued, progress, or terminal outcome
  → /results/{id}         preview, provenance, simulated markers
  → /operations/{correlationId}  operator-only safe diagnostics for one opaque record
```

| Step | Server responsibility | Map/client responsibility |
| --- | --- | --- |
| Selection | Parse GeoJSON, validate geometry/dates/limits/collection, persist only valid selection. | Leaflet supports pointer-based AOI drawing; a visible labelled GeoJSON field remains the keyboard alternative and serialises through the same server validation. |
| Offers | Enforce ownership and source policy; return bounded fixture/live offers. | Show offer context, not fulfilled preview. |
| Checkout | Revalidate ownership and selected offer; create order + queued investigation atomically. | Show simulated quote/no-payment statement; submit once. |
| Order status | Read persisted safe status, timestamps, and terminal result. | Simple refresh/polling only; no SignalR in P0. |
| Result | Enforce ownership; expose safe preview/provenance and source label. | Overlay/display preview and fixture marker data. |
| Operations | Enforce operator role and return redacted projection. | No customer-record controls. |

Leaflet owns interaction only. The server remains authoritative for GeoJSON validation, ownership, request bounds, selected offer, and lifecycle state.

For stable browser tests, the result page exposes fixture marker coordinates and simulated labels through a small JSON/data-attribute model. Tests assert identifiers, coordinates, and labels rather than a pixel-perfect screenshot.

### Map-first shell refinement

The [map-first web experience](../../specs/active/map-first-web-experience.md) refines this workflow into a full-viewport world-map shell with compact, accessible upper-corner navigation and responsive workflow panels. It preserves the route and access model above: the public home contains no protected data, a generic “purchase” link cannot bypass selection/offer validation, and the Buyer/Analyst `/orders` index uses its own ownership-filtered server-side projection. Platform Operators remain limited to safe operations/health context and receive no customer-record browser.

The shared layout, stylesheet, menu disclosure, map/panel composition, and no-network tile fallback are now locally implemented. `DEV-02B` adds the separately gated fixture-demo account route and public registration links; it does not widen customer data access or create production identity capability. Browser accessibility evidence remains later implementation work; local server-rendered/contract-test evidence is not a claim of browser, screen-reader, responsive, visual, or deployment proof.

## Operational record, health, and measurement model

For a persisted checkout investigation, each lifecycle change writes a safe `InvestigationEvent`. The persistence row uses `InvestigationId` only as an internal foreign key and `Sequence` only for stable lifecycle order. The operator projection contains only:

```text
CorrelationId, Timestamp, State, SourceMode,
FailureCategory, SafeMessageCode, SafeMessageText
```

`SafeMessageCode` and `SafeMessageText` are resolved only from the embedded safe-message catalogue before the public operator DTO is created. A persisted non-null code that is not on the allow-list becomes the fixed `diagnostic_details_unavailable` code/text rather than being echoed.

It deliberately excludes the internal investigation ID, order ID, owner, organisation, selection/AOI, offer, fixture outcome, result, preview, payload, exception, and credential/configuration values. `InvestigationPerformanceEvidence` is separate from that operator projection and is visible only through the existing Buyer-own/Analyst-same-organisation customer boundary. Current terminal fixture flows persist an explicit record with every metric unavailable; they never derive a measurement from deterministic fixture timestamps. The unregistered live terminal bridge persists only values it actually observes: monotonic acquisition duration, the selected preview's validated produced byte count on success, acquiring-to-terminal lifecycle duration where the UTC timestamps are ordered, and the effective preview size/byte/timeout limits. Catalogue duration, catalogue product count, and processing duration remain unavailable because the current checkout discovery path does not durably link those observations to an order. The comparison page renders unavailable as unavailable rather than zero or an estimate.

| Endpoint / check | Meaning |
| --- | --- |
| `/health/live` | Implemented local boundary: an anonymous Web-process response with no dependency probe. |
| `/health/ready` | Implemented local boundary: `200` only when a bounded real PostGIS connection probe succeeds and the named worker's durable heartbeat is fresh; database failure, a missing heartbeat, or a stale/future heartbeat returns `503`. The body contains only fixed overall and `database`/`worker` status strings. |
| Provider status | Separate from web liveness: `fixture`, `live-disabled`, `not-configured`, or `degraded`. Copernicus downtime must not make a fixture demonstration look broken. |

The health endpoints are intentionally anonymous so an orchestrator can use them, but they are not an operator dashboard and disclose no exception, description, connection string, timestamp, configuration, provider credential, or customer data. Fixture/live-disabled mode does not probe Copernicus or block local readiness; a controlled provider availability check belongs to `DEV-09`.

## Deployment and CI evidence shape

```text
Docker Compose
  separate Web + Worker + PostGIS services
  explicit one-shot Migrator maintenance profile
  named database + Web Data Protection key volumes
  optional reverse proxy/TLS only if a public demonstration endpoint is needed
```

The implemented [containerized runtime topology](containerized-runtime.md) keeps the SDK and satellite data out of the application runtime images, runs application containers as non-root with read-only filesystems, exposes no host database port, and applies operational migrations only through an explicit maintenance command. Current CI restores, formats, builds with warnings as errors, runs default offline fixture suites and explicit disposable PostGIS categories, and independently builds and smoke-tests the separated containers; its trusted SonarQube Cloud workflow imports coverage from the test layers. Browser tests, registry publication, remote deployment checks, and live-provider checks remain later work. A live provider must never become an implicit push-CI dependency.

The initial Hetzner recommendation is a private or temporarily exposed presentation environment. If public exposure is chosen, reverse proxy/TLS becomes mandatory before sharing the URL. This deployment-exposure choice is reserved for Gate A.

## Gate A review points

1. Confirm the conservative platform-operator boundary.
2. Confirm the Razor Pages flow and Leaflet-only client responsibility.
3. Confirm configuration-only live enablement and the redaction policy.
4. Confirm the health/readiness and operational-event minimum record.
5. Confirm private/temporary-first Hetzner exposure, with reverse proxy/TLS only for a public endpoint.
