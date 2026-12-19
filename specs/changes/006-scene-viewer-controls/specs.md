# 006 — Saved image controls

Created: 2026-12-19

Approved by the owner on 19 December 2026. Extends [004](../004-scene-viewer/specs.md) and [005](../005-sentinel-2-preview/specs.md) for US-07 AC5, FR-08 and QR-17.

On completed order and result pages, I want to explore an enlarged radar or optical image and get back to a known view.

- At 1× show the entire image. Disable Zoom out, Recenter and Reset view. Zoom in to 2× and 4× around the current focus. At 4× disable Zoom in.
- While enlarged, drag the image with the primary mouse button to pan. Stop on release or cancellation, including outside the frame. Retain native scrolling, touch swipes and keyboard panning.
- Enable Recenter only when the image is off centre. Recenter restores the middle of the image at the current zoom. Reset view returns to the complete image at 1× from any enlarged view, including a centred one.
- When the frame changes size, preserve the point at its centre and the zoom level within browser pixel rounding. Keep a centred view centred.
- Apply these behaviours after automatic completion and on reopening. Do not fetch another image, change page scroll intentionally, alter the saved PNG or change access. Without scripts retain the image and links.

See [acceptance scenarios](../../verification/acceptance-catalogue.md#saved-image-controls--change-006).
