(function enableSceneViewer() {
    "use strict";

    const frame = document.getElementById("scene-frame");
    if (!frame) {
        document.addEventListener("order-updated", enableSceneViewer, { once: true });
        return;
    }

    const image = document.getElementById("result-preview");
    const zoomIn = document.getElementById("scene-in");
    const zoomOut = document.getElementById("scene-out");
    const scale = document.getElementById("scene-scale");
    const center = document.getElementById("scene-center");
    const reset = document.getElementById("scene-reset");
    let zoom = 1;
    let drag = null;

    // Keep the point under the frame centre in image coordinates, independent of pixel size.
    let width = frame.clientWidth;
    let height = frame.clientHeight;
    let focusX = 0.5;
    let focusY = 0.5;

    function imageCoordinate(pixel, extent, previous) {
        if (Math.abs(pixel - extent / 2) <= 1) return 0.5;
        // Don't turn browser scroll rounding into a fresh pan on every resize.
        if (Math.abs(pixel - previous * extent) <= 0.5) return previous;
        return pixel / extent;
    }

    function trackPosition() {
        // A resize can clamp the scroll position before ResizeObserver restores the view.
        if (width !== frame.clientWidth || height !== frame.clientHeight || !width || !height) return;
        focusX = imageCoordinate(frame.scrollLeft + width / 2, frame.scrollWidth, focusX);
        focusY = imageCoordinate(frame.scrollTop + height / 2, frame.scrollHeight, focusY);
        center.disabled = focusX === 0.5 && focusY === 0.5;
    }

    function position(x, y) {
        frame.scrollLeft = x * frame.scrollWidth - width / 2;
        frame.scrollTop = y * frame.scrollHeight - height / 2;
        trackPosition();
    }

    function setZoom(level) {
        zoom = level;
        image.style.width = (zoom * 100) + "%";
        frame.dataset.enlarged = String(zoom > 1);
        zoomOut.disabled = zoom === 1;
        reset.disabled = zoom === 1;
        zoomIn.disabled = zoom === 4;
        scale.textContent = zoom + "×";
        if (zoom === 1) position(0.5, 0.5);
        else position(focusX, focusY);
    }

    function endDrag(event) {
        if (event.pointerId !== drag?.id) return;
        drag = null;
        delete frame.dataset.dragging;
        if (event.type !== "lostpointercapture") frame.releasePointerCapture(event.pointerId);
    }

    image.draggable = false;
    frame.addEventListener("pointerdown", event => {
        if (zoom === 1 || event.pointerType !== "mouse" || event.button !== 0 || drag) return;
        event.preventDefault();
        frame.setPointerCapture(event.pointerId);
        frame.dataset.dragging = "true";
        drag = {
            id: event.pointerId,
            x: frame.scrollLeft + event.clientX,
            y: frame.scrollTop + event.clientY
        };
    });
    frame.addEventListener("pointermove", event => {
        if (event.pointerId !== drag?.id) return;
        frame.scrollLeft = drag.x - event.clientX;
        frame.scrollTop = drag.y - event.clientY;
    });
    frame.addEventListener("pointerup", endDrag);
    frame.addEventListener("pointercancel", endDrag);
    frame.addEventListener("lostpointercapture", endDrag);
    frame.addEventListener("scroll", trackPosition);
    new ResizeObserver(() => {
        width = frame.clientWidth;
        height = frame.clientHeight;
        position(focusX, focusY);
    }).observe(frame);

    zoomIn.addEventListener("click", () => setZoom(zoom * 2));
    zoomOut.addEventListener("click", () => setZoom(zoom / 2));
    center.addEventListener("click", () => position(0.5, 0.5));
    reset.addEventListener("click", () => setZoom(1));
    document.getElementById("scene-controls").hidden = false;
    setZoom(1);
})();
