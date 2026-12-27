# Test-first delivery for change 002

Status: First checkout slice implemented and exercised. Verification remains open for the unchecked items below.

Follow the [specification](specs.md), [plan](plan.md) and [delivery routine](../../../docs/requirements/delivery-routine.md). For each slice, record the failing expectation, smallest passing change, regression result, skipped checks and limits.

- [x] **002-01 · Baseline alignment.** Before implementation reconcile US-11 AC2–3, US-04, US-05, US-07, FR-02/03/06–10/20/21 and the November scope note. Update the [map workflow](../../active/map-first-web-experience.md), [catalogue](../../verification/acceptance-catalogue.md) and [traceability matrix](../../../docs/testing/traceability.md). Preserve earlier results as historical evidence. Replace the AT-CHK-02 redirect expectation and retain the order index access tests.
- [ ] **002-02 · AT-CHK-04/05.** Add PostGIS area boundary, disabled-live, unsupported collection, unauthorised selection, stale offer and repeated confirmation cases. Extend CheckoutPostGisTests to prove the same order destination and one job. Verify a demo request never calls the provider.
- [ ] **002-03 · AT-LIVE-06.** Drive the same confirmed order through the Worker with controlled HTTP and real disposable PostGIS. Assert the exact trusted ring, dates and scene, valid PNG storage and persisted metadata. Exercise mismatched provenance, no valid pixels, rate limiting, timeouts, storage failure and repeated delivery.
- [ ] **002-04 · AT-RES-03/04/05.** Extend result Web integration tests with an isolated preview store. Verify inline and attachment headers, byte equality, repeat reads without reacquisition, missing files and the full direct-access matrix. Assert no download for NoData and no simulated markers for live imagery.
- [ ] **002-05 · AT-LIFE-04.** Use a controlled clock for progress, interrupted updates, terminal stop and manual refresh. Exercise keyboard, compact viewport, blocked tiles and scripts disabled. Verify no forced download on confirmation.
- [ ] **002-06 · End-to-end evidence.** In a fixture-backed test host, use the Aarhus GeoJSON and controlled provider from checkout through saved PNG. Record the SHA, environment, order status sequence, scene time and byte comparison. Run default CI and sequential disposable Infrastructure and Web PostGIS profiles. Only with separate approval repeat against live Copernicus. Record live and offline outcomes separately.

The definition of done includes verified ownership for every read, successful reopening after restart, explicit explanations for missing images and a working default offline workflow.

## First checkout run

Baseline 105d8d3, tests 9add979 and implementation ce2105d424dafbae6f707a6f4ab6f0e864504de1. See the [verification record](../../../docs/thesis/logbook.md#change-002-live-aarhus-checkout).

- AT-CHK-02/04 and AT-LIVE-06 passed for the controlled provider at the service boundary with PostGIS. Duplicate confirmation returned the same order. A separate approved live run returned the selected 8 October scene. The live run used a temporary one-order host with retries disabled.
- AT-RES-03/04/05 and AT-LIFE-04 have partial evidence. Automated tests covered matching PNG bytes, missing files, repeated reads, several direct access roles, interruption and terminal polling. The live browser showed the result and controls. No live file save or restart was verified.
- Release, formatting, 525 default tests, the client suite and 22 Web PostGIS tests passed. Infrastructure PostGIS passed 57 of 59 on PostgreSQL 18. Two baseline checks failed. Repeat on the pinned PostgreSQL 17 profile before PR review.
- Remaining checks include the full boundary and stale-offer matrix, a different organisation’s analyst, controlled HTTP through the entire flow, restart, keyboard, small viewport, blocked tiles and scripts disabled. Keep provider calls separately authorised.

## Subsequent verification

[PR #83](https://github.com/mitanuriel/DarkVessels/pull/83) merged as `9fbd186`. Both PostgreSQL 17 PostGIS steps passed in [CI](https://github.com/mitanuriel/DarkVessels/actions/runs/50409394115). The [18 December radar run](../../../docs/thesis/logbook.md#change-002-live-aarhus-checkout) displayed the result. Later [optical downloads](../../../docs/thesis/logbook.md#live-optical-checkout) and synthetic restart checks extend coverage without closing the entire radar boundary, failure and access matrix.
