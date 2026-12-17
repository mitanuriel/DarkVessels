# DarkVessels specifications

Start with the [constitution](constitution.md) for how to use these sources.

| Area | Specifications |
| --- | --- |
| Platform | [Validated scope and behaviour](platform/specs.md), [technical plan](platform/plan.md), [task backlog](platform/tasks.md) and [map-first interface](platform/map-first-web-experience.md) |
| Verification | [P0 acceptance scenarios](verification/acceptance-catalogue.md) and [fixture contract](verification/fixture-contract.md) for [versioned data](../fixtures/v1) |
| HTTP contracts | [Inbound operational health probes](contracts/operational-health.openapi.json) and [outbound Sentinel Hub subset](contracts/copernicus-sentinel-hub.openapi.yaml) consumed by the optional adapter |

The existing platform specification, plan and backlog cover the whole application. For a new feature, keep `specs.md`, `plan.md` and `tasks.md` together in `specs/<feature>/` under the same constitution.

Use the [traceability matrix](../docs/testing/traceability.md) to follow requirement IDs to scenarios. Check the [logbook](../docs/thesis/logbook.md) for what actually ran. The [project guide](../README.md#project-documentation) links to architecture, delivery guidance and runbooks.
