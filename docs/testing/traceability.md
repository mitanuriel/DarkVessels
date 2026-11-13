# DarkVessels — P0 Traceability Matrix

**Status:** Test-first design baseline — selected foundation scenarios are partially automated; full P0 coverage remains specified only\
**Purpose:** Connect each P0 requirement to a named acceptance scenario, future implementation slice, and thesis evidence.

**Related documents:** [product specification](../requirements/specs.md) · [technical plan](../requirements/plan.md) · [task backlog](../requirements/tasks.md) · [acceptance-test catalogue](acceptance-catalogue.md)

## Reading this matrix

- `AT-*` identifies a stable acceptance scenario in the catalogue. It does not mean the test exists or passes yet.
- Default scenarios use deterministic fixtures only. Provider-contract tests use a controlled fake; live checks are opt-in.
- Future evidence for an automated scenario is: implementation commit, test result/CI run, relevant safe artefact, and factual logbook entry.
- P1 requirements are deliberately not hidden inside P0 completion criteria.

## P0 story route

| P0 story | Functional requirements | Quality requirements | Scenario IDs | Planned layers | Slice | Planned evidence |
| --- | --- | --- | --- | --- | --- | --- |
| `US-00` Access and roles | `FR-18`, P0 role portion of `FR-23` | `QR-01`, `QR-07`, `QR-12`, `QR-14` | `AT-AUTH-01..04`, `AT-ORD-01` | Browser, authorisation integration, domain policy | `DEV-02`, `UX-03` | Seeded users, denial assertions, scoped order-list evidence, CI result |
| `US-16` Fixture-demo registration | `FR-27` | `QR-01`, `QR-03`, `QR-12`, `QR-14` | `AT-REG-01..02` | Fixture Web integration; browser route remains `DEV-10` | `DEV-02B` | Disabled-policy, antiforgery, Buyer-only/private-organisation, automatic-session, and safe-failure assertions |
| `US-15` Map-first navigation | `FR-25`, `FR-26` | `QR-01`, `QR-07`, `QR-12`, `QR-14`, `QR-17` | `AT-UX-01..04`, `AT-ORD-01` | Implemented markup/client contract and authorisation integration; fixture browser pending | `UX-02`, `UX-03` done; `DEV-10` | Shared-shell, scoped order-index, and role-safe-menu contract evidence; controlled viewport/browser evidence pending |
| `US-01` Map selection | `FR-01`, `FR-02`, `FR-19` | `QR-01`, `QR-02`, `QR-03`, `QR-05` | `AT-SEL-01..03` | Browser, validation domain, PostGIS | `DEV-03` | GeoJSON fixture, validation result, map evidence |
| `US-02` Bounded request | `FR-02`, `FR-07`, `FR-08` | `QR-01`, `QR-02`, `QR-03`, `QR-08`, `QR-09` | `AT-SEL-03..05`, `AT-OFFER-04`, `AT-CTL-01` | Domain, provider contract, worker, live opt-in | `DEV-03`, `DEV-09` | Effective-bounds record, captured request |
| `US-12` Offers | `FR-02`, `FR-07`, `FR-22` | `QR-01`, `QR-03..05`, `QR-08` | `AT-OFFER-01..04` | Fixture/provider contract, browser | `DEV-04`, `DEV-09` | Offer fixture, bounded query assertion |
| `US-11` Mock purchase | `FR-02..04`, `FR-09`, `FR-20`, `FR-22` | `QR-01`, `QR-03`, `QR-12` | `AT-SEL-01`, `AT-OFFER-03`, `AT-CHK-01..03`, `AT-LIFE-02` | Browser, domain, persistence/worker | `DEV-04`, `DEV-05` | Checkout evidence, order/job count |
| `US-03` Fixture run | `FR-05`, `FR-10` | `QR-01..05`, `QR-11` | `AT-FIX-01..02`, `AT-POL-01` | Fixture component, worker, browser label | `DEV-01`, `DEV-06` | Fixture manifest, no-network guard |
| `US-04` Live acquisition | `FR-04`, `FR-06..08`, failure-classification portion of `FR-11`, `FR-15`, `FR-21` | `QR-03`, `QR-04`, `QR-06`, `QR-08..10` | `AT-LIVE-01..05`, `AT-CFG-01`, `AT-CTL-01` | Provider-neutral contract, controlled HTTP adapter, worker bridge, explicit live opt-in | `DEV-09` | `36` hardened offline adapter tests pass; no-redirect `Category=LiveCopernicus` passed `1`, failed `0`, and returned one sanitised offer in `823 ms` (`1.3023 s` command); preview/provenance/order wiring remains pending |
| `US-05` Progress | `FR-04`, `FR-09` | `QR-01`, `QR-02`, `QR-10`, `QR-12`, `QR-14` | `AT-LIFE-01..03` | State-machine domain, integration, browser | `DEV-05`, `DEV-06` | Transition history, safe not-found result |
| `US-07` Result review | `FR-08..10`, `FR-19`, `FR-21` | `QR-01`, `QR-03`, `QR-11` | `AT-RES-01..02` | Result integration, browser | `DEV-06`, `DEV-07` | Result/provenance and UI assertions |
| `US-14` Simulated markers | `FR-24` | `QR-01`, `QR-11`, `QR-15` | `AT-MAP-01..03` | Map contract, fixture browser | `DEV-07` | Marker coordinate/label evidence |
| `US-09` Operations | `FR-14`, `FR-15`, `FR-16` | `QR-01`, `QR-06`, `QR-10`, `QR-14` | `AT-OPS-01..03`, `AT-CFG-01` | Operational-record, health, redaction integration | `DEV-08` | Redacted event/log capture, health result |

## P0 functional-requirement coverage

| Requirement group | Scenario route |
| --- | --- |
| `FR-01`, `FR-02`, `FR-19` — selection and validation | `AT-SEL-01..04` |
| `FR-03`, `FR-04`, `FR-09`, `FR-20` — order and lifecycle | `AT-CHK-01..03`, `AT-LIFE-01..03` |
| `FR-05`, `FR-10` — fixtures and labels | `AT-OFFER-01`, `AT-FIX-01..02`, `AT-RES-01..02` |
| `FR-06..08`, `FR-15`, `FR-21` — controlled live provider and provenance | `AT-SEL-04..05`, `AT-OFFER-04`, `AT-LIVE-01..05`, `AT-CFG-01` |
| `FR-11` — safe failure classification only | `AT-LIVE-04` |
| `FR-14`, `FR-15`, `FR-16` — safe operations and health | `AT-OPS-01..03`, `AT-CFG-01` |
| `FR-18`, P0 role portion of `FR-23` — access boundaries | `AT-AUTH-01..04`, `AT-ORD-01`, `AT-LIFE-03`, `AT-OPS-01` |
| `FR-27` — fixture-demo registration boundary | `AT-REG-01..02` |
| `FR-25`, `FR-26` — map-first shell and non-pointer workflow | `AT-UX-01..04`, `AT-ORD-01`, `AT-SEL-01..02`, `AT-RES-01..02` |
| `FR-22` — offers and no-offer prevention | `AT-OFFER-01..04` |
| `FR-24` — simulated markers only | `AT-MAP-01..03` |

`FR-11` retry, `FR-12`, `FR-13`, `FR-17`, and the persisted analyst-review part of `FR-23` are P1. They do not block the P0 acceptance baseline.

## Quality-requirement coverage

| Quality requirement | Scenario / verification route |
| --- | --- |
| `QR-01` | `AT-POL-01` plus every P0 `AT-*` scenario |
| `QR-02` | `AT-CTL-01`, `AT-LIFE-01`, `AT-FIX-01` |
| `QR-03` | `AT-FIX-02`, `AT-LIVE-05`, `AT-POL-01`, `AT-REG-01..02` |
| `QR-04` | `AT-OFFER-04`, `AT-LIVE-01..02` |
| `QR-05` | `AT-FIX-01`, `AT-POL-01` |
| `QR-06` | `AT-CFG-01`, `AT-OPS-02` |
| `QR-07` | This matrix, `AT-POL-01`, future logbook/evidence links |
| `QR-08` | `AT-LIVE-03..04` |
| `QR-09` | `AT-CTL-01`; retry/cleanup behaviour remains P1 |
| `QR-10` | `AT-LIFE-01`, `AT-OPS-01` |
| `QR-11` | `AT-RES-02`, `AT-MAP-02..03` |
| `QR-12` | `AT-AUTH-01..04`, `AT-REG-01..02`, `AT-ORD-01`, `AT-CHK-01..03` |
| `QR-13` | `DV-DEP-01` planned deployment verification |
| `QR-14` | `AT-AUTH-03..04`, `AT-REG-01..02`, `AT-ORD-01`, `AT-LIFE-03`, `AT-OPS-01` |
| `QR-15` | `AT-MAP-01..02` |
| `QR-16` | `CI-01` workflow: formatter, warning-free Release build, default fixture suites, and explicit disposable PostGIS categories; future browser/live/deployment gates remain separate until their artefacts exist. |
| `QR-17` | `AT-UX-01..04`, `AT-ORD-01`; existing `AT-SEL-01..02` keyboard/HTML paths; current semantic HTML/Node disclosure proof; fixture-browser viewport/focus evidence remains `DEV-10`. |

## Coverage result

All 51 P0 user-story acceptance criteria are mapped to one or more named scenarios in the catalogue. The [fixture contract v1](fixture-contract.md) and [test strategy](test-strategy.md) were approved at Gate A. Local evidence now includes domain/lifecycle/fixture-offer/checkout rules, real-PostGIS selection persistence and access, fixture Identity/session claims, fixture-demo Buyer registration with a private generated organisation identifier, draft validation, authenticated creation with safe no-write paths, fixture-only source-policy persistence, input-map and review-map contracts, a retained keyboard GeoJSON input alternative, a fresh database round trip for `text[]`, source mode, AOI, persisted review-route map HTML, a protected simulated checkout/order-status test-host path, controlled checkout collision recovery, and the map-first shared shell with role-safe markup/client contracts. This remains partial implementation evidence—not a claim that the complete acceptance scenarios, browser map behaviour, keyboard/screen-reader execution, responsive visual/contrast evaluation, terminal result/provenance handling, broader result/operations authorisation, or the P0 platform have passed.

`DEV-09D` adds local offline evidence for the CDSE OAuth/Sentinel-1 catalogue adapter plus one authorised live OAuth/catalogue result. Because the adapter remains unregistered, this does not add a confirmed-order, preview, Process API, persisted-provenance, Worker/Web, or end-to-end `US-04` result.
