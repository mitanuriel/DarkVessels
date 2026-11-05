(() => {
    "use strict";

    const mapElement = document.getElementById("selection-review-map");
    const status = document.getElementById("selection-review-map-status");

    if (!mapElement || !status || !window.L) {
        if (status) {
            status.textContent = "The selected area map is unavailable.";
        }
        return;
    }

    status.textContent = "Loading selected area map.";

    let geometry;
    try {
        geometry = JSON.parse(mapElement.dataset.aoiGeojson || "");
    } catch {
        status.textContent = "The selected area cannot be rendered safely.";
        return;
    }

    const ring = geometry?.type === "Polygon" && Array.isArray(geometry.coordinates) &&
        geometry.coordinates.length === 1 && Array.isArray(geometry.coordinates[0])
        ? geometry.coordinates[0]
        : null;

    const firstCoordinate = ring?.[0];
    const lastCoordinate = ring?.at(-1);

    const hasValidWgs84Coordinates = Array.isArray(ring) && ring.every(coordinate =>
        Array.isArray(coordinate) && coordinate.length === 2 &&
        Number.isFinite(coordinate[0]) && Number.isFinite(coordinate[1]) &&
        coordinate[0] >= -180 && coordinate[0] <= 180 &&
        coordinate[1] >= -90 && coordinate[1] <= 90);
    const hasThreeDistinctVertices = hasValidWgs84Coordinates && new Set(
        ring.slice(0, -1).map(coordinate => `${coordinate[0]},${coordinate[1]}`)).size >= 3;

    if (!ring || ring.length < 4 || !hasValidWgs84Coordinates || !hasThreeDistinctVertices ||
        !firstCoordinate || !lastCoordinate ||
        firstCoordinate[0] !== lastCoordinate[0] || firstCoordinate[1] !== lastCoordinate[1]) {
        status.textContent = "The selected area cannot be rendered safely.";
        return;
    }

    const map = window.L.map(mapElement, {
        zoomControl: false,
        dragging: false,
        scrollWheelZoom: false,
        doubleClickZoom: false,
        boxZoom: false,
        keyboard: false,
        touchZoom: false
    });
    window.L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: "&copy; <a href=\"https://www.openstreetmap.org/copyright\">OpenStreetMap</a>"
    }).addTo(map);

    const polygon = window.L.polygon(
        ring.map(coordinate => [coordinate[1], coordinate[0]]),
        { color: "#1f5a94", interactive: false })
        .addTo(map);
    map.fitBounds(polygon.getBounds(), { padding: [20, 20], maxZoom: 13 });
    status.textContent = "The selected area is shown on this read-only map.";
})();
