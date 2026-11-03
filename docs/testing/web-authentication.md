# DarkVessels — Fixture Identity Web-Integration Profile

**Status:** First local Identity/session proof completed on 3 November 2026; not a deployment or external-authentication configuration\
**Trace:** Partial `AT-AUTH-01`, `AT-AUTH-02`, and `AT-AUTH-04`; `DEV-02`\
**Purpose:** Keep the first sign-in and role boundary testable without a real user account, deployed database, or public network.

## What this proof covers

The local `WebApplicationFactory` test host proves that:

1. an anonymous request to the protected selection placeholder is challenged to `/account/login`;
2. a runtime-seeded fixture buyer can submit the antiforgery-protected sign-in form and receive a cookie-backed session;
3. the resulting page exposes only the expected safe identity context: display name, organisation, and role;
4. the same protected page allows the fixture maritime analyst; and
5. the fixture platform operator is redirected to a safe access-denied page without customer context.

The fixture identities come from the embedded committed [`users.json`](../../fixtures/v1/users.json). The test host generates a unique non-production password in memory for each factory instance. No password, real/deployment connection string, browser toggle, external identity provider, live credential, or real user account is committed.

## Deliberate test boundary

- Production composition defaults to the PostgreSQL Identity provider and requires an explicit `ConnectionStrings:Identity` value; no such runtime environment is configured or tested here.
- The test host selects one shared in-memory SQLite provider before EF services are registered. It is a local relational test seam for Identity/cookie behaviour, not evidence of PostgreSQL Identity compatibility or application migrations.
- The current test profile deliberately supplies `FixtureIdentity:SeedEnabled`. The implementation is configuration-gated rather than environment-gated, so before any non-test demo/deployment restrict demonstrator provisioning to an explicit demo/test environment and replace `EnsureCreatedAsync` with migrations.
- `WebApplicationFactory` exercises HTTP endpoints and Razor rendering through an in-memory test server. It is not a real-browser, public-network, CI/CD, or Hetzner run.

## Command

```sh
dotnet test tests/DarkVessels.Web.IntegrationTests/DarkVessels.Web.IntegrationTests.csproj --no-restore
```

The ordinary solution command stays offline and does not start Docker. The separate PostGIS category remains opt-in as documented in [postgis-integration.md](postgis-integration.md).

## Remaining work

This proof does not yet create a `RequestingUser` from trusted claims and use it to retrieve a persisted selection. It also does not cover registration, password recovery, lockout, a real browser, full selection creation, or production Identity migrations. The next `DEV-02` slice connects the existing session claims to the persisted resource access boundary.
