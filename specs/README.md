# DarkVessels specifications

Start with the [constitution](constitution.md) for how to use these sources.

| Area | Specifications |
| --- | --- |
| Active baseline | [Validated scope and behaviour](active/specs.md), [technical plan](active/plan.md), [task backlog](active/tasks.md) and [map-first interface](active/map-first-web-experience.md) |
| Verification | [P0 acceptance scenarios](verification/acceptance-catalogue.md) and [fixture contract](verification/fixture-contract.md) for [versioned data](../fixtures/v1) |
| HTTP contracts | [Inbound operational health probes](contracts/operational-health.openapi.json) and [outbound Sentinel Hub subset](contracts/copernicus-sentinel-hub.openapi.yaml) used by the integrated, opt-in live provider |

For significant new features, use the [change index](changes/README.md). The existing stories stay together in the active baseline.

Use the [traceability matrix](../docs/testing/traceability.md) to follow requirement IDs to scenarios. Check the [logbook](../docs/thesis/logbook.md) for what actually ran. The [project guide](../README.md#project-documentation) links to architecture, delivery guidance and runbooks.
