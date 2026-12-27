# Repository map by task

Choose a route below, then check the [active story](../specs/active/specs.md) and [acceptance scenario](../specs/verification/acceptance-catalogue.md) by ID. The [traceability matrix](testing/traceability.md) connects them to requirements. For significant new features, follow the [change index](../specs/changes/README.md) to the applicable `specs/changes/NNN-slug/` specification, plan and tasks.

Use the [specification map](../specs/README.md) for scope and behaviour, [AGENTS.md](../AGENTS.md) for permissions and verification, and the [dependency graph](architecture/as-is-dependency-graph.md) for project and runtime relationships.

## Integrated fixture workflow

| Task and scope | Start here → implementation | Focused tests | Evidence to capture |
| --- | --- | --- | --- |
| Date bounds · US-02 · AT-SEL-03 | [Draft validation](../src/DarkVessels.Web/Selections/SelectionDraftValidator.cs) → [DateRange](../src/DarkVessels.Domain/Selections/DateRange.cs) | [Domain limits](../tests/DarkVessels.Domain.Tests/Selections/DateRangeTests.cs), [form validation](../tests/DarkVessels.Web.IntegrationTests/Selections/SelectionDraftValidatorTests.cs) | Same day, maximum span, over-limit and reversed dates |
| Simulated purchase · US-11 · AT-CHK-02 | [Checkout page](../src/DarkVessels.Web/Pages/Selections/Checkout.cshtml.cs) → [confirmation service](../src/DarkVessels.Infrastructure/Checkout/CheckoutConfirmationService.cs) | [Confirmation](../tests/DarkVessels.Infrastructure.IntegrationTests/Checkout/CheckoutConfirmationServiceTests.cs), [PostGIS checkout](../tests/DarkVessels.Web.IntegrationTests/Checkout/CheckoutPostGisTests.cs) | Counts before and after confirmation, one order and one queued investigation |
| Order visibility · US-00, US-15 · AT-ORD-01 | [Orders page](../src/DarkVessels.Web/Pages/Orders/Index.cshtml.cs) → [visibility query](../src/DarkVessels.Infrastructure/Orders/PurchaseOrderReadService.cs) | [Order list](../tests/DarkVessels.Web.IntegrationTests/Checkout/OrderIndexTests.cs), [read service](../tests/DarkVessels.Infrastructure.IntegrationTests/Orders/PurchaseOrderReadServiceTests.cs) | Buyer’s own orders, analyst’s organisation and excluded records |
| Offline fulfilment · US-03 · AT-FIX-01, AT-FIX-02 | [Worker registration](../src/DarkVessels.Worker/WorkerComposition.cs) → [fixture processor](../src/DarkVessels.Infrastructure/Workers/FixtureInvestigationProcessor.cs) | [Processor](../tests/DarkVessels.Infrastructure.IntegrationTests/Workers/FixtureInvestigationProcessorTests.cs), [worker cycle](../tests/DarkVessels.Infrastructure.IntegrationTests/Workers/FixtureWorkerCycleTests.cs) | Repeatable [fixture](../specs/verification/fixture-contract.md) outcome, source label and network isolation |
| Simulated markers · US-14 · AT-MAP-01 through AT-MAP-03 | [Result page](../src/DarkVessels.Web/Pages/Results/Details.cshtml) → [marker catalogue](../src/DarkVessels.Infrastructure/Results/FixtureResultMarkerCatalog.cs) and [map script](../src/DarkVessels.Web/wwwroot/js/result-map.js) | [Catalogue](../tests/DarkVessels.Infrastructure.IntegrationTests/Results/FixtureResultMarkerCatalogTests.cs), [client](../tests/client/result-map.test.mjs) | Coordinates, simulation label and absence of simulated markers on live results |
| Readiness · US-09 · AT-OPS-03 | [Inbound contract](../specs/contracts/operational-health.openapi.json) → [heartbeat check](../src/DarkVessels.Web/Operations/WorkerHeartbeatHealthCheck.cs) | [Contract](../tests/DarkVessels.Web.IntegrationTests/Operations/OperationalHealthContractTests.cs), [endpoints](../tests/DarkVessels.Web.IntegrationTests/Operations/HealthEndpointTests.cs) | Separate liveness and readiness responses for missing or stale heartbeats |

## Live checkout and protected previews

[Web](../src/DarkVessels.Web/Program.cs) and [Worker](../src/DarkVessels.Worker/WorkerComposition.cs) default to fixtures. With live access enabled, [checkout configuration](../src/DarkVessels.Infrastructure/Providers/LiveCheckoutComposition.cs) allows Sentinel-1 GRD and adds Sentinel-2 L2A when `SourcePolicy:Sentinel2Enabled` is true. One [LiveWorkerCycle](../src/DarkVessels.Infrastructure/Workers/FixtureWorkerCycle.cs) processes confirmed orders for either collection. For US-04 (AT-LIVE-01 through AT-LIVE-06 and AT-S2-01 through AT-S2-06), follow the [outbound contract](../specs/contracts/copernicus-sentinel-hub.openapi.yaml) to the [Copernicus adapter](../src/DarkVessels.Infrastructure/Providers/CopernicusDataProvider.cs). Start with [controlled HTTP tests](../tests/DarkVessels.Infrastructure.IntegrationTests/Providers/CopernicusDataProviderTests.cs) and [preview tests](../tests/DarkVessels.Infrastructure.IntegrationTests/Providers/CopernicusProcessAcquisitionTests.cs). Record request bounds and redaction separately from [authorised live checks](testing/copernicus-live.md).

Check [Worker composition](../tests/DarkVessels.Infrastructure.IntegrationTests/Workers/WorkerCompositionTests.cs) and [PostGIS checkout](../tests/DarkVessels.Web.IntegrationTests/Checkout/CheckoutPostGisTests.cs). Compare the [local radar result](thesis/logbook.md#change-002-live-aarhus-checkout) and [optical downloads](thesis/logbook.md#live-optical-checkout). The radar trial hosted Worker logic inside Web. The optical trial launched separate Web and Worker processes locally. Hosted [fixture upgrades](thesis/logbook.md#private-automatic-upgrades) exercised separate services.

## Isolated experiments

For ML data or optical quality work, use the experiment branch’s own versioned scope, tests and logbook under `docs/experiments/<name>/` and `experiments/<name>/`. Keep those results separate from fixture evidence. Simulated markers do not establish vessel detection.

## Handoff and maintenance

- Share the baseline commit, scenario IDs, intended files and evidence owner. Coordinate overlapping edits to contracts, composition roots, migrations and shared logs before parallel work.
- Follow the [PostGIS runbook](testing/postgis-integration.md) for database checks. Record actual results, skips and limits in the task and [logbook](thesis/logbook.md). Update the [evidence index](thesis/evidence-index.md) when relevant. Listed tests are starting points, not proof of acceptance.
- When a change moves a linked source, replaces a focused test or changes runtime wiring, update the affected route in the same PR. During review, follow that route against the branch head.

## Delivery and deployment

[Change 007](../specs/changes/007-deployment/specs.md) · [Automatic main CD workflow](../.github/workflows/cd.yml) · [Release guide](deployment/release.md) · [Release tests](../tests/release.sh)
