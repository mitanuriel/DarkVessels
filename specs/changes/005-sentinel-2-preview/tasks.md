# 005 — Test-first delivery checklist

Baseline develop 9fbd186. Approved for implementation. See the [specification](specs.md), [plan](plan.md) and [scenarios](../../verification/acceptance-catalogue.md#sentinel-2-preview-scenarios--change-005).

- [x] S2-01 · Resolve TDD-05 with the owner. If approved, amend the active source policy, US-01/02/04/07/11/12/15, plan, backlog, fixture notes, map guidance and traceability. Keep historical scope decisions intact. Confirm quote policy and the contract change before implementation.
- [x] S2-02 · AT-S2-01/02. Specify outbound OpenAPI alternatives first. Write failing offline tests for collection isolation, optical metadata, time boundaries, unknown and invalid cloud percentages, disabled mode, 512/513 closed positions and outgoing byte limits. Prove rejected inputs make zero provider calls.
- [x] S2-03 · AT-S2-03/04. Start with failing synthetic adapter and connected Buyer → checkout → Worker → result tests. Check duplicate and stale confirmations, contributor identity, RGB channel order, valid black pixels, alpha, empty mask, wrong products and archive limits. Verify no published file or result on failure. Run both local PostGIS suites sequentially and verify the supported PostgreSQL 17 profile in CI.
- [x] S2-04 · AT-S2-05/06. Test protected HTTP responses and the existing viewer first. Exercise desktop, narrow touch, keyboard, blocked tiles, no scripts, automatic completion and restart with synthetic images. Retain historical radar and dual-collection fixture regression cases.
- [x] S2-05 · Record actual commands, outcomes, limitations and per-collection evidence. Keep default tests offline. A separate live trial requires explicit owner approval of scope and request budget. No implicit retries.

## Verification

The [logbook](../../../docs/thesis/logbook.md#sentinel-2-offline-verification) records commands, failures and evidence for the implementation on top of 0c3a3d8. The local release run passed 548 offline tests and 23 Web PostGIS tests. On PostgreSQL 18, 58 Infrastructure PostGIS tests passed and two legacy schema checks failed. Keep the PostgreSQL 17 CI result separate. Browser checks used synthetic data. That offline run used no live service or deployment.

[PR #84](https://github.com/mitanuriel/DarkVessels/pull/84) at `fdf5412` passed both PostgreSQL 17 PostGIS steps in [CI](https://github.com/mitanuriel/DarkVessels/actions/runs/50484822617) and merged as `42fbf34`. The subsequent [local live trial](../../../docs/thesis/logbook.md#live-optical-checkout) covered two simulated purchases and optical PNG downloads. [Viewer checks](../../../docs/thesis/logbook.md#saved-image-controls-verification) reused those orders.
