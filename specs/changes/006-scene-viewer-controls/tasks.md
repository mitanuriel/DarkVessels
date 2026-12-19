# Saved image controls delivery

Baseline develop 42fbf34. [Specification](specs.md) · [Plan](plan.md) · [Acceptance](../../verification/acceptance-catalogue.md#saved-image-controls--change-006)

- [x] VIEW-03 · Extend client and protected page tests before implementing drag, Recenter and Reset view. Verify AT-VIEW-03.
- [x] VIEW-04 · Cover focus preservation, resize and cancellation. Verify AT-VIEW-04 in Chromium on two saved orders without new acquisitions. Record evidence and limits.

## Verification

The client regression tests and the protected page test first failed on the previous viewer. Release build, format verification, 548 offline .NET tests and client coverage passed. Verified both saved optical orders and both result pages in Chrome without new acquisitions. Touch used emulation and automatic completion used a controlled initial page. See the [verification record](../../../docs/thesis/logbook.md#saved-image-controls-verification) for commands, measured results and limits.
