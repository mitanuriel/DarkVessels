# DarkVessels

DarkVessels is a controlled mock/test platform for the final Datamatiker project. It recreates relevant technical and DevOps principles from a maritime data-acquisition workflow without recreating the former startup's proprietary platform, data, or analytical models.

## Current status

Gate A and the .NET foundation safety gate have passed. The fixture-mode MVP is in Phase 2: PostgreSQL-backed accounts and orders, explicit session or bounded persistent login, safe sign-out, selection, offers, simulated checkout, fixture fulfilment/results, redacted operations diagnostics, and a local worker-heartbeat/readiness boundary are implemented and evidenced. Separate lightweight Web, Worker, PostGIS, and one-shot Migrator containers now provide a locally and CI-verified predeployment foundation. A [private fixture upgrade](docs/thesis/logbook.md#private-fixture-upgrade) on Hetzner preserved saved orders. Public access, full archive recovery, cross-version rollback and performance measurements remain open.

**Before merging to main or starting CI on main**, read the [release procedure](docs/deployment/release.md#release-procedure). Once the automatic workflow is on main, either action can publish new images and update the private VM. Use a pull request or a manual CI run on develop for verification without deployment.

## Specifications

- [Specification map](specs/README.md) and [constitution](specs/constitution.md)
- [Product specification](specs/active/specs.md)
- [Progressive .NET technical plan](specs/active/plan.md)
- [TDD-first task backlog](specs/active/tasks.md)
- [Map-first web experience](specs/active/map-first-web-experience.md)
- [P0 acceptance-test catalogue](specs/verification/acceptance-catalogue.md)
- [Fixture contract v1](specs/verification/fixture-contract.md)
- [Operational health OpenAPI contract](specs/contracts/operational-health.openapi.json)
- [Copernicus Sentinel Hub OpenAPI client projection](specs/contracts/copernicus-sentinel-hub.openapi.yaml)

## Project documentation

- [Repository map by task](docs/repository-map.md) — implementation paths, focused tests and evidence
- [Test-first delivery routine](docs/requirements/delivery-routine.md)
- [P0 traceability matrix](docs/testing/traceability.md)
- [Test strategy and source policy](docs/testing/test-strategy.md)
- [CI verification profile](docs/testing/ci-pipeline.md)
- [Minimal domain and lifecycle design](docs/architecture/minimal-domain-and-lifecycle.md)
- [Security, UI flow, and operations design](docs/architecture/security-ui-operations.md)
- [Containerized runtime topology and local runbook](docs/architecture/containerized-runtime.md)
- [As-is dependency graph](docs/architecture/as-is-dependency-graph.md)
- [Repository guide for AI-assisted work](AGENTS.md)
- [DateRange mutation pilot and feasibility](docs/testing/mutation-testing-feasibility.md)
- [Gate A review](docs/architecture/gate-a-review.md)
- [Thesis evidence logbook](docs/thesis/logbook.md)
- [Thesis evidence index](docs/thesis/evidence-index.md)

## Intended initial platform

- ASP.NET Core Razor Pages with a small Leaflet map component
- PostgreSQL with PostGIS
- One .NET Worker Service
- Fixture-first acquisition, followed by controlled Copernicus integration
- Docker Compose, CI/CD, and deployable Hetzner environment

The implementation remains intentionally small: no production CV/AIS detection, real payments, microservices, external message broker, or bulk native satellite downloads in the initial release.

## Local container fixture stack

Copy `.env.example` to `.env`, replace both demonstration passwords, then run:

```bash
docker compose build postgis web worker migrator
docker compose up -d --wait postgis
docker compose --profile maintenance run --rm migrator
docker compose up -d web worker
curl --fail http://127.0.0.1:5055/health/live
curl --fail http://127.0.0.1:5055/health/ready
```

The Migrator is an explicit operational-schema maintenance step; Web and Worker never apply those schema changes at startup. PostgreSQL and ASP.NET Core Data Protection use named volumes, so normal service restarts and container replacement preserve accounts, orders, and protected-login keys. `docker compose down -v` deliberately deletes those local volumes. See the [containerized runtime decision](docs/architecture/containerized-runtime.md) for security controls, measured image sizes, cleanup commands, and remaining deployment limitations.
