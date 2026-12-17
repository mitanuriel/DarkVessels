# DarkVessels — Gate A Review

**Status:** Approved by the project owner on 2 November 2026\
**Purpose:** Record the last architecture decisions required before creating .NET test projects and beginning red/green implementation.

**Related documents:** [technical plan](../../specs/platform/plan.md) · [task backlog](../../specs/platform/tasks.md) · [fixture contract](../../specs/verification/fixture-contract.md) · [minimal domain/lifecycle design](minimal-domain-and-lifecycle.md) · [security/UI/operations design](security-ui-operations.md)

## Evidence assembled for review

All recommendations below were approved as written. This approval authorises the narrowly scoped .NET foundation work described in the start condition; it does not approve additional product scope.

| Gate requirement | Current design evidence | Status |
| --- | --- | --- |
| Minimal .NET architecture | Lean Razor Pages, Leaflet, Identity, EF Core/PostGIS, one Worker Service, PostgreSQL job record, Docker Compose. | Approved on 2 November 2026. |
| Test-first strategy and source separation | P0 acceptance catalogue, traceability matrix, fixture contract, offline-first test strategy, opt-in live checks. | Approved on 2 November 2026. |
| Request limits and collection scope | Configurable v1 fixture values; both collections in fixture mode; Sentinel-1 first for live mode. | Approved on 2 November 2026. |
| Security and organisation boundaries | Buyer own-record access; analyst same-organisation access; operator redacted diagnostics only. | Approved on 2 November 2026. |
| Deployment/operational evidence | Compose web/worker/PostGIS, health/readiness, structured safe events, private/temporary-first Hetzner recommendation. | Approved on 2 November 2026. |

## Recommended decisions

| Decision | Recommendation | Why it is the lean safe choice |
| --- | --- | --- |
| Test framework | .NET 10 + xUnit for the initial domain test layer. | Standard, minimal, and sufficient for red/green learning. |
| Default source | Fixture mode with no network or credentials. | Preserves a demonstrable, repeatable MVP. |
| Live source | Copernicus enabled only by server-side configuration; begin with Sentinel-1. | Retains the validated live requirement without making the demo brittle. |
| Live-run control | Deployment/server configuration only in P0; no browser toggle or runtime operator action. | Avoids exposing a sensitive operational switch before its security model and live integration are proven. |
| Collection selection | A selection may request Sentinel-1, Sentinel-2, or both; one order selects one offer/collection. | Matches “and/or” scope while keeping checkout simple. |
| Request bounds | 25 km² AOI, 31 inclusive days, 5 offers, 1024×1024 / 2 MiB preview, one worker. | Small enough for a mock platform and directly testable/configurable. |
| Operator scope | Cross-organisation redacted operational data and health only; no customer AOI/image/result access by default. | Minimises sensitive-data exposure and simplifies access tests. |
| PostGIS test runtime | Explicit Docker Compose test profile; default tests need no Docker. | Real spatial evidence without slowing ordinary TDD feedback. |
| Hetzner exposure | Private or temporarily exposed by default; use reverse proxy/TLS before any public URL. | Fits a presentation server that can be powered down safely. |

## Start condition after approval

Once the recommendations above are approved, the next commit creates only:

```text
src/DarkVessels.Domain/
tests/DarkVessels.Domain.Tests/
```

The first implementation action is a failing test for reversed dates (`AT-SEL-02`), followed by the smallest domain code to make it pass. No web, worker, database, or live-provider code is created in that first slice.

## What this review does not approve

- Real payment, user registration, SSO, retry automation, cleanup automation, AIS matching, CV/vessel detection, or native satellite-product downloads.
- A live credential, external API call, public endpoint, or Hetzner deployment.
- Any claim that tests, containers, health checks, or the platform already run.

**Later scope note, 12 November 2026:** this historical Gate A exclusion remains true for production user registration. The project owner subsequently approved only the narrow, explicitly configured fixture-demo exception in [`US-16` / `FR-27`](../../specs/platform/specs.md): it creates a Buyer-only account with a server-generated private organisation identifier and has no production onboarding, email, recovery, lockout, invitation, role-administration, or deployment implication.

## Foundation safety-gate result

This is a post-Gate-A local feasibility decision, not another scope approval.

| Safety-gate statement | Factual evidence |
| --- | --- |
| A C# domain rule can be implemented through a failing test. | [`LOG-2026-11-02-07`](../thesis/logbook.md#log-2026-11-02-07--gate-a-approved-and-first-daterange-tdd-slice-completed) records the `DateRange` compile-red, assertion-red, and green sequence. |
| A bounded AOI persists/reloads in PostgreSQL/PostGIS. | [`LOG-2026-11-02-09`](../thesis/logbook.md#log-2026-11-02-09--real-postgis-aoi-persistence-proven-with-an-explicit-local-profile) records the real spatial round trip. |
| A fixture job crosses the worker boundary and persists a final state. | [`LOG-2026-11-03-01`](../thesis/logbook.md#log-2026-11-03-01--fixture-processor-persists-a-deterministic-no_data-outcome) records the narrow processor/persistence proof. |
| Buyer/analyst access is enforced on persisted data. | [`LOG-2026-11-03-02`](../thesis/logbook.md#log-2026-11-03-02--persisted-access-proof-completes-the-net-foundation-safety-gate) records the real-PostGIS resource-filter proof. |

**Decision, 3 November 2026:** the foundation safety gate passed. Continue with .NET for the fixture-mode MVP. This decision does not claim Identity/session authentication, a hosted worker, atomic concurrent claiming, the full P0 flow, migrations, live Copernicus, CI/CD, or Hetzner deployment.
