# Change 003 — Delivery checklist

Baseline 3ba7c3e on feature/live-preview-checkout. Owner approved at 9235755.

- [x] RECT-01 — Resolve square snapping and defaults with the owner. Incorporate the [criteria](specs.md) and reconcile AT-UX-05 before coding.
- [x] RECT-02 — For AT-RECT-01/02 extend [client tests](../../../tests/client/selection-map.test.mjs) first. Check all four directions, unequal spans, panning, cancellation and stale form data. Capture a meaningful failure with npm run test:client, implement and rerun.
- [x] RECT-03 — For AT-RECT-02/03 add failing Web checks for labelled controls and review before changing markup. Recheck AT-SEL-01..03 and AT-UX-03/05. Exercise desktop and touch in fixture mode, including the Rotterdam example. Record observed outline, submitted geometry, commands and limitations before PR review.

Verification at 9235755 was documentation only. For implementation commands, failures and passing fixture runs see the [verification record](../../../docs/thesis/logbook.md#selection-and-saved-scene-verification).

Pass — relative file links resolved with Python pathlib and `git diff --cached --check` passed for the documentation slice.
