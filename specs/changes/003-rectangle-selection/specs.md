# 003 — Two-click rectangles and squares

Created: 2026-12-18

Status: Proposed for owner review. The [v1.4 baseline](../../active/specs.md) remains in force.

A Buyer or Maritime Analyst wants a square over a harbour without aligning four clicks. In the existing polygon workflow, the third click closes a triangle and offers purchase. A preview clipped to that triangle can leave much of the image transparent.

## Proposed addition to US-01 (AC5) and US-15 (AC7–8)

1. On New data selection, keep Polygon as the initial tool. Offer **Rectangle** alongside it with **Keep square** checked on entry. Explain “Click one corner, then the opposite corner.” Support two taps on touch screens.
2. The first click marks a fixed corner. When the pointer moves, preview the outline. Keep the second corner accessible without hover. Show “Choose the opposite corner” and withhold area actions while incomplete.
3. With Keep square on, fit a north-up square inside the two-click box on the displayed map. Use the shorter span for both sides, anchored at the first corner in the direction clicked. Show the snapped corner and explain the adjustment. With Keep square off, use both corners exactly. Square describes the map outline. Distances on the ground can vary with latitude.
4. The second valid click closes a four-corner draft. Show the complete outline without covering it with controls. Further map clicks leave it unchanged. Offer Remove area and the existing purchase review. Drawing alone never submits. Cancelling an unfinished shape or removing a completed one retains dates and collection. Require explicit cancellation or removal before changing tools with a draft.
5. Reject zero width or height and invite another second click. Preserve the configured area limit (currently 25 km²), server validation, labelled GeoJSON alternative, polygon editing and explicit confirmation. Review and fulfilment use the same selected footprint. Existing preview dimensions and coverage rules remain unchanged.

**Decision for review.** Keep square defaults on and snaps inward so the tool never includes territory beyond the two clicks. An unrestricted rectangle can be wider than it is tall.

See [acceptance examples](../../verification/acceptance-catalogue.md#proposed-two-click-selection--change-003), [plan](plan.md) and [tasks](tasks.md).
