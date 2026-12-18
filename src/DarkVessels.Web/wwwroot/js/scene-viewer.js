(function enableSceneViewer() {
    "use strict";

    const frame = document.getElementById("scene-frame");
    if (!frame) {
        document.addEventListener("order-updated", () => {
            if (document.getElementById("scene-frame")) enableSceneViewer();
        }, { once: true });
        return;
    }
    const image = document.getElementById("result-preview");
    const zoomIn = document.getElementById("scene-in");
    const zoomOut = document.getElementById("scene-out");
    const scale = document.getElementById("scene-scale");
    const center = document.getElementById("scene-center");
    let zoom = 1;

    const recenter = () => {
        frame.scrollLeft = (zoom - 1) * frame.clientWidth / 2;
        frame.scrollTop = (zoom - 1) * frame.clientHeight / 2;
    };

    const resize = factor => {
        const x = frame.scrollLeft + frame.clientWidth / 2;
        const y = frame.scrollTop + frame.clientHeight / 2;
        zoom *= factor;
        image.style.width = (zoom * 100) + "%";
        frame.scrollLeft = x * factor - frame.clientWidth / 2;
        frame.scrollTop = y * factor - frame.clientHeight / 2;
        zoomOut.disabled = zoom === 1;
        zoomIn.disabled = zoom === 4;
        scale.textContent = zoom + "×";
    };

    zoomIn.addEventListener("click", () => resize(2));
    zoomOut.addEventListener("click", () => resize(0.5));
    center.addEventListener("click", recenter);
    document.getElementById("scene-controls").hidden = false;
    resize(1);
})();
