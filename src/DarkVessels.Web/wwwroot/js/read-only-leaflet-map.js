(() => {
    "use strict";

    const createReadOnlyMap = (mapElement, status) => {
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
        }).once("tileerror", () => {
            status.textContent += " Some background map tiles are unavailable.";
        }).addTo(map);
        return map;
    };

    window.DarkVesselsMaps = window.DarkVesselsMaps || {};
    window.DarkVesselsMaps.createReadOnlyMap = createReadOnlyMap;
})();
