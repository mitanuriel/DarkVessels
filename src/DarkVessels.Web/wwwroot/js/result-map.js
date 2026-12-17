(() => {
    "use strict";

    const simulatedDemoLabel = "Simulated demo marker";
    const mapElement = document.getElementById("result-map");
    const status = document.getElementById("result-map-status");

    if (!mapElement || !status || !window.L ||
        typeof window.DarkVesselsMaps?.createReadOnlyMap !== "function") {
        if (status) {
            status.textContent = "The simulated marker map is unavailable.";
        }
        return;
    }

    let markers;
    try {
        markers = JSON.parse(mapElement.dataset.markerJson || "");
    } catch {
        status.textContent = "The simulated marker map cannot be rendered safely.";
        return;
    }

    const hasValidMarker = marker => marker && typeof marker.id === "string" &&
        marker.id.trim().length > 0 && typeof marker.label === "string" &&
        marker.label === simulatedDemoLabel && Number.isFinite(marker.latitude) &&
        Number.isFinite(marker.longitude) && marker.longitude >= -180 &&
        marker.longitude <= 180 && marker.latitude >= -90 && marker.latitude <= 90;
    const markerIds = Array.isArray(markers)
        ? new Set(markers.map(marker => marker?.id))
        : new Set();

    if (!Array.isArray(markers) || markers.length === 0 || !markers.every(hasValidMarker) ||
        markerIds.size !== markers.length) {
        status.textContent = "The simulated marker map cannot be rendered safely.";
        return;
    }

    const map = window.DarkVesselsMaps.createReadOnlyMap(mapElement, status);

    const markerLayer = window.L.featureGroup(markers.map((marker, index) => {
        const popupContent = document.createElement("span");
        popupContent.textContent = marker.label;
        const pin = window.L.marker([marker.latitude, marker.longitude], {
            keyboard: true,
            alt: `${marker.label} ${index + 1}, latitude ${marker.latitude}, longitude ${marker.longitude}`
        }).bindPopup(popupContent);

        // Leaflet 1.9 handles Enter. Map-wide keyboard navigation stays disabled.
        pin.on("keydown", ({ originalEvent }) => {
            if (originalEvent.key === " ") {
                originalEvent.preventDefault();
                pin.openPopup();
            } else if (originalEvent.key === "Escape") {
                pin.closePopup();
            }
        });
        return pin;
    })).addTo(map);

    map.fitBounds(markerLayer.getBounds(), { padding: [20, 20], maxZoom: 13 });
    status.textContent = `The map shows ${markers.length} simulated demo markers.`;
})();
