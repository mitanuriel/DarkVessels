# Change 003 — Proposed plan

After approval, update the active selection story, map-first guidance, plan, backlog, acceptance inventory and traceability together. Keep the existing selection and checkout boundaries.

- Add labelled controls and accessible draft feedback to [New](../../../src/DarkVessels.Web/Pages/Selections/New.cshtml). Keep the existing form and keyboard alternative usable without JavaScript.
- In [selection-map.js](../../../src/DarkVessels.Web/wwwroot/js/selection-map.js), separate an empty draft, anchored corner and completed outline from polygon point accumulation. Store the anchor geographically. Project both points at the current zoom for snapping, then convert the four corners to a closed longitude/latitude GeoJSON Polygon. Panning and zooming must preserve completed geometry. Ignore map drags and control clicks.
- Reuse the current validation and review flow. Clear stale coordinates on cancel or removal. Keep server bounds authoritative. No new dependency, storage, HTTP contract, imagery transformation or provider call is required for drawing.
