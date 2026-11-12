# DarkVessels — Fixture Identity Web-Integration Profile

**Status:** Fixture Identity/session, claims-to-access-context, protected persisted-resource, anonymous-denial, fixture-demo registration, and scoped order-index proof completed locally; not a deployment or production-registration configuration\
**Trace:** Partial `AT-AUTH-01` to `AT-AUTH-04`; `AT-REG-01` to `AT-REG-02`; `AT-ORD-01`; `DEV-02`, `DEV-02B`, `UX-03`\
**Purpose:** Keep the first sign-in and role boundary testable without a real user account, deployed database, or public network.

## What this proof covers

The local `WebApplicationFactory` test host proves that:

1. an anonymous request to the protected selection placeholder is challenged to `/account/login`;
2. a runtime-seeded fixture buyer can submit the antiforgery-protected sign-in form and receive a cookie-backed session;
3. the resulting page renders the expected safe identity context: display name, organisation, and role, with the organisation and role derived from a validated domain `RequestingUser` rather than raw page-level claims;
4. the same protected page allows the fixture maritime analyst; and
5. the fixture platform operator is redirected to a safe access-denied page without customer context.
6. only when explicitly configured alongside seeded fixture identity, a visitor can submit an antiforgery-protected demo-registration form that creates exactly one Buyer-only identity with a fresh server-generated private organisation identifier, signs in, and reaches the protected selection map.
7. disabled, duplicate, invalid, and already-authenticated registration attempts create no extra identity/session, echo no password, and accept neither a role nor an existing organisation identifier.
8. a Buyer or Maritime Analyst can reach the protected order index only through the canonical session context; its Razor contract emits safe summaries only, while the real PostGIS query limits Buyer to own orders and Analyst to same-organisation orders. An anonymous visitor is challenged and a Platform Operator is denied before that list boundary is called.

The direct claim-to-context tests prove that the factory accepts exactly one authenticated identity with one nonblank user ID, organisation ID, and canonical supported role, and rejects unauthenticated, missing, duplicate, more-than-one-authenticated-identity, numeric, or unknown values with one generic error.

## Opt-in persisted-selection proof

When the explicit local PostGIS profile is configured, the same test host proves a narrow HTTP path: fixture cookie → canonical `RequestingUser` → server-side `DataSelectionReadService` filter → `/selections/{id}`. Buyer A can read Buyer A's persisted selection and Analyst A can read Buyer B's same-organisation selection. Buyer A cannot read Buyer B's selection, Buyer C cannot read Buyer A's selection, and an unknown identifier receives the same bare `404` response as the unowned request. The response bodies contain none of the seeded owner, organisation, collection, date, or selection-ID metadata. The ordinary fixture-identity suite separately proves the platform operator is redirected to access denied for the detail route before its handler runs.

The seeded fixture identities come from the embedded committed [`users.json`](../../fixtures/v1/users.json). The test host generates a unique non-production password in memory for each factory instance. Registered demonstration identities instead exist only in the test host's local Identity database; they are not committed fixtures. No password, real/deployment connection string, browser toggle, external identity provider, live credential, or real user account is committed.

## Opt-in checkout and order proof

The same guarded PostGIS profile also now proves a narrow authenticated checkout path: Buyer A's fixture cookie is converted into the trusted requester context; the checkout GET re-reads the persisted selection, rediscovers the fixture offer, and emits a requester-bound protected confirmation envelope without writing an order. Its antiforgery POST crosses the actual durable checkout service and redirects to the resulting queued order. A repeated POST returns that same order. The no-offer and unowned selection paths return a safe `404` with no order/investigation. The persisted order-read service separately proves Buyer-own, same-organisation Analyst, cross-organisation, and Platform Operator outcomes; the HTTP order page shows only safe queued/fixture/quote data for the authorised buyer.

## Scoped order-index proof

The protected `/orders` route receives the canonical requester from the existing claims factory and calls the same server-side order-read boundary as order detail. Its list query filters Buyer by both user and organisation, Maritime Analyst by organisation, and every other role to an empty result. It projects only the order link, collection, fixture source mode, lifecycle state, and acquired timestamp before materialisation. The Razor contract renders a role-appropriate heading, an empty state, and safe detail links; it intentionally has no owner, organisation, selection, confirmation, correlation, quote, source identifier, result, preview, fixture-outcome, diagnostic, generic checkout, bulk-action, or operator-customer output. The test host proves anonymous challenge and Platform Operator denial before the list seam is invoked, and the disposable PostGIS suite proves the actual ownership boundary.

## Opt-in anonymous state and record-view proof

The same guarded PostGIS profile seeds one selection, succeeded order, investigation, and result. An anonymous no-redirect client obtains a valid antiforgery token from the sign-in page, then attempts a valid selection-create POST, a checkout-confirmation POST, and order/result GETs. Each request is challenged to the sign-in route before a page handler or durable service can act. A before/after snapshot proves that the selection, order, investigation, and result counts are identical. The valid token is intentional: it prevents antiforgery rejection from masking an authorisation regression. The anonymous checkout body uses an invalid confirmation envelope because a requester-bound valid envelope cannot exist for an unauthenticated visitor; the observed sign-in challenge confirms the envelope is not evaluated.

## Deliberate test boundary

- Production composition defaults to the PostgreSQL Identity provider and requires explicit `ConnectionStrings:Identity` and `ConnectionStrings:DarkVessels` values; no production runtime environment is configured or tested here.
- The test host selects one shared in-memory SQLite provider before EF services are registered. It is a local relational test seam for Identity/cookie behaviour, not evidence of PostgreSQL Identity compatibility or application migrations.
- Ordinary web tests provide a syntactically valid, unused loopback data-selection connection only so the required composition can start; they do not open a PostGIS connection. The opt-in persisted-selection tests instead use the guarded disposable loopback profile documented in [postgis-integration.md](postgis-integration.md).
- The current test profile deliberately supplies `FixtureIdentity:SeedEnabled`. The implementation is configuration-gated rather than environment-gated, so before any non-test demo/deployment restrict demonstrator provisioning to an explicit demo/test environment and replace `EnsureCreatedAsync` with migrations.
- Fixture-demo registration additionally requires `DemoRegistration:Enabled=true` and seeded fixture identity. It is fail-closed otherwise. This is not evidence that a production database has Identity migrations, a registration policy, email confirmation, recovery, lockout, rate limiting, invitation workflow, or a public deployment configuration.
- `WebApplicationFactory` exercises HTTP endpoints and Razor rendering through an in-memory test server. It is not a real-browser, public-network, CI/CD, or Hetzner run.
- The factory tests construct `ClaimsPrincipal` instances directly. They prove the conversion rule, not that a malformed cookie has been forged and rejected over HTTP.

## Command

```sh
dotnet test tests/DarkVessels.Web.IntegrationTests/DarkVessels.Web.IntegrationTests.csproj --no-restore
```

The ordinary command stays offline and does not start Docker. The separate PostGIS category remains opt-in as documented in [postgis-integration.md](postgis-integration.md).

## Remaining work

This proof uses the authenticated session context to retrieve persisted selections, scoped order summaries, orders, and results safely, and it separately proves anonymous state-changing/record-view attempts have no durable effect. It now covers only the narrow fixture-demo registration exception and the role-safe order-index boundary; it does not cover production/open registration, email confirmation, password recovery, lockout, rate limiting, organisation invitations/approval, a real browser, full selection listing/update, PostgreSQL Identity round trips, or production Identity migrations. `DEV-02`, `DEV-02B`, and `UX-03` are fixture-mode functional slices; those remaining items belong to later browser, production-hardening, or deployment work.
