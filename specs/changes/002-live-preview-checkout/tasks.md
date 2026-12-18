# Test-first delivery for change 002

Status: Planned. No implementation or execution evidence is claimed here.

Follow the [specification](specs.md), [plan](plan.md) and [delivery routine](../../../docs/requirements/delivery-routine.md). For each slice, record the failing expectation, smallest passing change, regression result, skipped checks and limits.

- [ ] **002-01 · Baseline alignment.** Before implementation reconcile US-11 AC2–3, US-04, US-05, US-07, FR-02/03/06–10/20/21 and the November scope note. Update the [map workflow](../../active/map-first-web-experience.md), [catalogue](../../verification/acceptance-catalogue.md) and [traceability matrix](../../../docs/testing/traceability.md). Preserve earlier results as historical evidence. Replace the AT-CHK-02 redirect expectation and retain the order index access tests.
- [ ] **002-02 · AT-CHK-04/05.** Add PostGIS area boundary, disabled-live, unsupported collection, unauthorised selection, stale offer and repeated confirmation cases. Extend CheckoutPostGisTests to prove the same order destination and one job. Verify a demo request never calls the provider.
- [ ] **002-03 · AT-LIVE-06.** Drive the same confirmed order through the Worker with controlled HTTP and real disposable PostGIS. Assert the exact trusted ring, dates and scene, valid PNG storage and persisted metadata. Exercise mismatched provenance, no valid pixels, rate limiting, timeouts, storage failure and repeated delivery.
- [ ] **002-04 · AT-RES-03/04/05.** Extend result Web integration tests with an isolated preview store. Verify inline and attachment headers, byte equality, repeat reads without reacquisition, missing files and the full direct-access matrix. Assert no download for NoData and no simulated markers for live imagery.
- [ ] **002-05 · AT-LIFE-04.** Use a controlled clock for progress, interrupted updates, terminal stop and manual refresh. Exercise keyboard, compact viewport, blocked tiles and scripts disabled. Verify no forced download on confirmation.
- [ ] **002-06 · End-to-end evidence.** In a fixture-backed test host, use the Aarhus GeoJSON and controlled provider from checkout through saved PNG. Record the SHA, environment, order status sequence, scene time and byte comparison. Run default CI and sequential disposable Infrastructure and Web PostGIS profiles. Only with separate approval repeat against live Copernicus. Record live and offline outcomes separately.

The definition of done includes verified ownership for every read, successful reopening after restart, explicit explanations for missing images and a working default offline workflow.
