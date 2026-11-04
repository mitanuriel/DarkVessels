(() => {
    "use strict";

    const mapElement = document.getElementById("selection-map");
    const aoiInput = document.getElementById("Input_AoiGeoJson");
    const fallback = document.getElementById("selection-map-fallback");
    const status = document.getElementById("selection-map-status");
    const undoButton = document.getElementById("selection-map-undo");
    const clearButton = document.getElementById("selection-map-clear");

    if (!mapElement || !aoiInput || !fallback || !status || !undoButton || !clearButton || !window.L) {
        return;
    }

    const map = window.L.map(mapElement).setView([56.1, 10.2], 7);
    window.L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: "&copy; <a href=\"https://www.openstreetmap.org/copyright\">OpenStreetMap</a>"
    }).addTo(map);

    const vertices = window.L.layerGroup().addTo(map);
    let polygonLayer = null;
    let points = [];

    const normaliseCoordinate = coordinate => Number(coordinate.toFixed(6));

    const render = () => {
        vertices.clearLayers();

        if (polygonLayer) {
            map.removeLayer(polygonLayer);
            polygonLayer = null;
        }

        points.forEach((point, index) => {
            window.L.circleMarker([point.latitude, point.longitude], {
                radius: 5,
                color: "#1f5a94",
                fillOpacity: 1
            })
                .bindTooltip(`Vertex ${index + 1}`)
                .addTo(vertices);
        });

        if (points.length >= 3) {
            polygonLayer = window.L.polygon(
                points.map(point => [point.latitude, point.longitude]),
                { color: "#1f5a94" })
                .addTo(map);

            const coordinates = points.map(point => [point.longitude, point.latitude]);
            coordinates.push([...coordinates[0]]);
            aoiInput.value = JSON.stringify({ type: "Polygon", coordinates: [coordinates] });
            status.textContent = "Area selected. You can undo the last point or clear the area.";
        } else {
            aoiInput.value = "";
            status.textContent = points.length === 0
                ? "Click at least three map points to draw an area."
                : `Add ${3 - points.length} more point${3 - points.length === 1 ? "" : "s"} to draw an area.`;
        }

        undoButton.disabled = points.length === 0;
        clearButton.disabled = points.length === 0;
    };

    const loadExistingPolygon = () => {
        if (!aoiInput.value.trim()) {
            return true;
        }

        try {
            const geometry = JSON.parse(aoiInput.value);
            if (geometry.type !== "Polygon" || !Array.isArray(geometry.coordinates) ||
                geometry.coordinates.length !== 1 || !Array.isArray(geometry.coordinates[0])) {
                return false;
            }

            const coordinates = geometry.coordinates[0];
            const closingCoordinate = coordinates.at(-1);
            const exteriorCoordinates = closingCoordinate && coordinates.length > 1 &&
                closingCoordinate[0] === coordinates[0][0] && closingCoordinate[1] === coordinates[0][1]
                ? coordinates.slice(0, -1)
                : coordinates;

            if (!exteriorCoordinates.every(coordinate =>
                Array.isArray(coordinate) && coordinate.length === 2 &&
                Number.isFinite(coordinate[0]) && Number.isFinite(coordinate[1]))) {
                return false;
            }

            points = exteriorCoordinates.map(coordinate => ({
                longitude: coordinate[0],
                latitude: coordinate[1]
            }));
            return true;
        } catch {
            return false;
        }
    };

    if (!loadExistingPolygon()) {
        status.textContent = "The submitted area could not be drawn. Correct the GeoJSON input below.";
        return;
    }

    fallback.hidden = true;
    map.on("click", event => {
        points.push({
            latitude: normaliseCoordinate(event.latlng.lat),
            longitude: normaliseCoordinate(event.latlng.lng)
        });
        render();
    });

    undoButton.addEventListener("click", () => {
        points.pop();
        render();
    });

    clearButton.addEventListener("click", () => {
        points = [];
        render();
    });

    render();
})();
