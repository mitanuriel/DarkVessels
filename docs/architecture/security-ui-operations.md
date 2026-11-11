# DarkVessels — Security, UI Flow, and Operational Design

**Status:** Approved direction at Gate A on 2 November 2026; implementation remains incremental\
**Tasks:** `ARC-05`, `ARC-06`, `ARC-07`\
**Purpose:** Keep the web workflow, security boundary, and DevOps evidence small enough for a solo project while preserving the validated P0 behaviour.

**Related documents:** [product specification](../requirements/specs.md) · [minimal domain/lifecycle design](minimal-domain-and-lifecycle.md) · [test strategy](../testing/test-strategy.md)

## Authentication, roles, and ownership

Use ASP.NET Core Identity with cookie authentication and seeded demonstrator accounts only. P0 deliberately excludes registration, password recovery, SSO, and external identity providers.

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

The operator projection exposes only correlation ID, lifecycle timestamp/state, source mode, outcome/error category, configured limits, and safe message. `DEV-08A` implements the correlated lifecycle portion. `DEV-08B` adds a controlled diagnostic-redaction boundary: transient raw input is dropped, a closed server-side diagnostic kind maps to an allow-listed category/code/message, and an unknown kind receives one fixed fallback. Health/readiness remains separate work.

### Current implementation evidence

The first web slice now uses ASP.NET Core Identity with a cookie session, fixture-role seeding in the test host, and an antiforgery-protected sign-in form. Buyer and maritime-analyst sessions may reach the protected selection form; an operator is redirected to a safe access-denied page. A server-side factory translates exactly one authenticated identity and its single required user, organisation, and canonical role claims into the domain `RequestingUser`; the form and creation boundary derive ownership from that context rather than request input or raw page-level values. The composition root also accepts only `SourcePolicy:Mode=Fixture` with `SourcePolicy:LiveEnabled=false` and snapshots the canonical `fixture` label server-side; it does not expose a browser toggle or enable a live path. Ordinary Web tests replace the write service with a recording double: they prove invalid posts make zero creation calls and valid Buyer/Analyst posts carry trusted ownership before redirect. The protected `/selections/{id}` review route passes that context to the persisted server-side filter before a read-only AOI-map serializer receives the selection; no map-data endpoint accepts a selection ID. An ordinary test double proves the trusted requester and narrow map contract. A fresh opt-in Web/PostGIS run now proves valid Buyer creation, safe no-write results for self-intersecting and over-area AOIs, Buyer-own and same-organisation analyst persisted review renders, and indistinguishable bare `404` responses for unknown/unowned records. The checkout link appears only after authorised offer discovery; its GET revalidates selection and offer before data-protecting a server-generated confirmation bound to the trusted user/organisation/role. Its antiforgery POST must unprotect and route-match that confirmation before the durable service reauthorises it again. The protected order route applies the Buyer-own/Analyst-same-organisation rule and rejects platform-operator customer access. `DEV-08A` additionally gives only a Platform Operator an opaque `/operations/{correlationId}` detail route. It reads directly from a narrow event projection and renders correlation ID, UTC lifecycle timestamps/state, source mode, failure category, and safe message code; it has no browse/list route and does not materialize a purchase order, selection, offer, result, owner, or organisation. These are local Web/test-host and PostGIS proofs, not a deployed identity configuration, a browser test, raw-diagnostic redaction, health/readiness evidence, or broad operations authorisation; see the [web authentication test runbook](../testing/web-authentication.md).

`DEV-08B` adds an Infrastructure-only `RawDiagnosticInput` boundary for controlled test input. The recorder reads only its closed `DiagnosticKind`, drops raw payload/configuration text rather than attempting to preserve a scrubbed version, maps to an allow-listed failure category/code, resolves a public-safe message from embedded `safe-errors.json`, persists only the safe category/code through the existing lifecycle event, and writes a structured `ILogger` entry with only correlation ID and safe fields. Unknown input uses `diagnostic_details_unavailable`; it is never echoed. The read service resolves any persisted failed category/code through the same fixed diagnostic definitions and catalogue before the operator DTO is produced, so an untrusted stored category or code also becomes the generic fallback. Default tests capture the structured log; real-PostGIS and protected HTTP tests use `TEST_SECRET_SENTINEL_6F2B` plus token-/configuration-like strings and prove their absence from serialised operator data and rendered HTML. This remains controlled local evidence, not a live-provider payload, real credential, deployed log sink, browser, or health/readiness proof.

## Configuration and secret policy

Bind validated options once at application startup; application/domain code receives typed policy values instead of reading environment variables directly.

```text
SourcePolicy__Mode=Fixture
SourcePolicy__LiveEnabled=false
ConnectionStrings__DarkVessels=...
Copernicus__ClientId=...
Copernicus__ClientSecret=...
```

- Commit only safe defaults and `.env.example` documentation; `.env`, local user secrets, and server secrets remain ignored.
- The web application can report `fixture`, `live-disabled`, `not-configured`, or degraded provider state. It must not expose a browser toggle that enables live access.
- Web and worker processes receive live credentials only through their server/test environment when live mode is enabled.
- Never log request headers, credential values, raw provider payloads, full connection strings, or local preview paths.
- Every error becomes a normalised category plus safe message code before it reaches a user or durable event record.
- Redaction tests use the inert fixture sentinel `TEST_SECRET_SENTINEL_6F2B`, never a real secret.

## Lean Razor Pages workflow

```text
Sign in
  → /selections/new       draw AOI, select dates and collection(s)
  → /selections/{id}      review validated selection and offers
  → /checkout/{id}        simulated quote and confirm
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

## Operational record, health, and measurement model

For a persisted checkout investigation, each lifecycle change writes a safe `InvestigationEvent`. The persistence row uses `InvestigationId` only as an internal foreign key and `Sequence` only for stable lifecycle order. The operator projection contains only:

```text
CorrelationId, Timestamp, State, SourceMode,
FailureCategory, SafeMessageCode, SafeMessageText
```

`SafeMessageCode` and `SafeMessageText` are resolved only from the embedded safe-message catalogue before the public operator DTO is created. A persisted non-null code that is not on the allow-list becomes the fixed `diagnostic_details_unavailable` code/text rather than being echoed.

It deliberately excludes the internal investigation ID, order ID, owner, organisation, selection/AOI, offer, fixture outcome, result, preview, payload, exception, and credential/configuration values. Duration/size/product-count metrics remain future evidence fields: they will be added only when a real measurement source exists, never estimated from fixture timings.

| Endpoint / check | Meaning |
| --- | --- |
| `/health/live` | Planned: web process is running. |
| `/health/ready` | Planned: database is reachable and a worker heartbeat is recent enough for the configured environment. |
| Provider status | Separate from web liveness: `fixture`, `live-disabled`, `not-configured`, or `degraded`. Copernicus downtime must not make a fixture demonstration look broken. |

## Deployment and CI evidence shape

```text
Docker Compose
  web + worker + PostGIS
  named database volume + mounted preview volume
  optional reverse proxy/TLS only if a public demonstration endpoint is needed
```

Current CI restores, formats, builds with warnings as errors, runs default offline fixture suites, and runs explicit disposable PostGIS categories; its separate trusted SonarQube Cloud workflow imports coverage from the same layers. Browser tests, image build, deployment checks, and live-provider checks remain later work. A live provider must never become an implicit push-CI dependency.

The initial Hetzner recommendation is a private or temporarily exposed presentation environment. If public exposure is chosen, reverse proxy/TLS becomes mandatory before sharing the URL. This deployment-exposure choice is reserved for Gate A.

## Gate A review points

1. Confirm the conservative platform-operator boundary.
2. Confirm the Razor Pages flow and Leaflet-only client responsibility.
3. Confirm configuration-only live enablement and the redaction policy.
4. Confirm the health/readiness and operational-event minimum record.
5. Confirm private/temporary-first Hetzner exposure, with reverse proxy/TLS only for a public endpoint.
