(() => {
    "use strict";

    const mapElement = document.getElementById("home-map");
    const fallback = document.getElementById("home-map-fallback");

    if (!mapElement || !fallback || !window.L) {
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
    }).setView([20, 0], 2);
    const tiles = window.L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 19,
        attribution: "&copy; <a href=\"https://www.openstreetmap.org/copyright\">OpenStreetMap</a>"
    });

    tiles.once("tileerror", () => {
        fallback.textContent = "The global map tiles are unavailable. The demonstration description and navigation remain available.";
    });
    tiles.addTo(map);
    fallback.textContent = "A global map overview is available. This public page contains no catalogue or protected data.";
})();
