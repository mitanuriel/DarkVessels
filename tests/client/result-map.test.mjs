import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import vm from "node:vm";

const resultMapPath = resolve("src/DarkVessels.Web/wwwroot/js/result-map.js");
const resultMapScript = readFileSync(resultMapPath, "utf8");
const readOnlyLeafletMapPath = resolve("src/DarkVessels.Web/wwwroot/js/read-only-leaflet-map.js");
const readOnlyLeafletMapScript = readFileSync(readOnlyLeafletMapPath, "utf8");
const selectionReviewMapPath = resolve("src/DarkVessels.Web/wwwroot/js/selection-review-map.js");
const selectionReviewMapScript = readFileSync(selectionReviewMapPath, "utf8");

function renderResultMap({
    markerJson,
    leafletAvailable = true,
    mapAvailable = true,
    mapHelperAvailable = true,
    statusAvailable = true
}) {
    const calls = {
        maps: [],
        markers: [],
        popups: [],
        tiles: []
    };
    const mapElement = mapAvailable ? { dataset: { markerJson } } : null;
    const status = statusAvailable ? { textContent: "" } : null;
    const map = {
        fitBounds(bounds, options) {
            calls.fitBounds = { bounds, options };
        }
    };
    const leaflet = {
        map(element, options) {
            calls.maps.push({ element, options });
            return map;
        },
        tileLayer(url, options) {
            calls.tiles.push({ url, options });
            return {
                once(event, callback) {
                    assert.equal(event, "tileerror");
                    calls.tileError = callback;
                    return this;
                },
                addTo(target) {
                    assert.equal(target, map);
                    return this;
                }
            };
        },
        marker(coordinates, options) {
            const marker = {
                on(event, callback) {
                    assert.equal(event, "keydown");
                    marker.keydown = callback;
                    return marker;
                },
                openPopup() { marker.open = true; },
                closePopup() { marker.open = false; },
                bindPopup(content) {
                    calls.popups.push(content);
                    return marker;
                }
            };
            calls.markers.push({ coordinates, options });
            return marker;
        },
        featureGroup(markers) {
            calls.markerGroup = markers;
            return {
                addTo(target) {
                    assert.equal(target, map);
                    return this;
                },
                getBounds() {
                    return "safe-marker-bounds";
                }
            };
        }
    };
    const document = {
        getElementById(id) {
            return id === "result-map" ? mapElement : id === "result-map-status" ? status : null;
        },
        createElement(tagName) {
            assert.equal(tagName, "span");
            return { textContent: "" };
        }
    };

    const context = {
        Array,
        JSON,
        Number,
        Set,
        document,
        window: leafletAvailable ? { L: leaflet } : {}
    };
    if (mapHelperAvailable) {
        vm.runInNewContext(readOnlyLeafletMapScript, context, { filename: readOnlyLeafletMapPath });
    }

    vm.runInNewContext(resultMapScript, context, { filename: resultMapPath });

    return { calls, status };
}

function renderSelectionReviewMap({
    aoiGeoJson,
    leafletAvailable = true,
    mapAvailable = true,
    mapHelperAvailable = true,
    statusAvailable = true
}) {
    const calls = {
        maps: [],
        polygons: [],
        tiles: []
    };
    const mapElement = mapAvailable ? { dataset: { aoiGeojson: aoiGeoJson } } : null;
    const status = statusAvailable ? { textContent: "" } : null;
    const map = {
        fitBounds(bounds, options) {
            calls.fitBounds = { bounds, options };
        }
    };
    const leaflet = {
        map(element, options) {
            calls.maps.push({ element, options });
            return map;
        },
        tileLayer(url, options) {
            calls.tiles.push({ url, options });
            return {
                once(event, callback) {
                    assert.equal(event, "tileerror");
                    calls.tileError = callback;
                    return this;
                },
                addTo(target) {
                    assert.equal(target, map);
                    return this;
                }
            };
        },
        polygon(coordinates, options) {
            calls.polygons.push({ coordinates, options });
            return {
                addTo(target) {
                    assert.equal(target, map);
                    return this;
                },
                getBounds() {
                    return "safe-selection-bounds";
                }
            };
        }
    };
    const context = {
        Array,
        JSON,
        Number,
        Set,
        document: {
            getElementById(id) {
                return id === "selection-review-map"
                    ? mapElement
                    : id === "selection-review-map-status"
                        ? status
                        : null;
            }
        },
        window: leafletAvailable ? { L: leaflet } : {}
    };

    if (mapHelperAvailable) {
        vm.runInNewContext(readOnlyLeafletMapScript, context, { filename: readOnlyLeafletMapPath });
    }
    vm.runInNewContext(selectionReviewMapScript, context, { filename: selectionReviewMapPath });

    return { calls, status };
}

const safeMarkers = JSON.stringify([
    {
        id: "marker-demo-001",
        latitude: 56.004,
        longitude: 10.003,
        label: "Simulated demo marker"
    },
    {
        id: "marker-demo-002",
        latitude: 56.006,
        longitude: 10.007,
        label: "Simulated demo marker"
    }
]);

{
    const { calls, status } = renderResultMap({ markerJson: safeMarkers });

    assert.equal(calls.maps.length, 1);
    assert.equal(calls.maps[0].options.zoomControl, false);
    assert.equal(calls.maps[0].options.dragging, false);
    assert.equal(calls.maps[0].options.scrollWheelZoom, false);
    assert.equal(calls.maps[0].options.doubleClickZoom, false);
    assert.equal(calls.maps[0].options.boxZoom, false);
    assert.equal(calls.maps[0].options.keyboard, false);
    assert.equal(calls.maps[0].options.touchZoom, false);
    assert.equal(calls.tiles[0].url, "https://tile.openstreetmap.org/{z}/{x}/{y}.png");
    assert.equal(calls.markers[0].coordinates[0], 56.004);
    assert.equal(calls.markers[0].coordinates[1], 10.003);
    assert.equal(calls.markers[1].coordinates[0], 56.006);
    assert.equal(calls.markers[1].coordinates[1], 10.007);
    assert.deepEqual(calls.popups.map(popup => popup.textContent), ["Simulated demo marker", "Simulated demo marker"]);
    assert.equal(calls.markers[0].options.keyboard, true);
    assert.equal(calls.markers[0].options.alt, "Simulated demo marker 1, latitude 56.004, longitude 10.003");
    assert.equal(calls.markers[1].options.alt, "Simulated demo marker 2, latitude 56.006, longitude 10.007");
    const first = calls.markerGroup[0];
    let prevented = false;
    first.keydown({ originalEvent: { key: " ", preventDefault() { prevented = true; } } });
    assert.equal(prevented, true);
    assert.equal(first.open, true);
    first.keydown({ originalEvent: { key: "Tab" } });
    assert.equal(first.open, true);
    first.keydown({ originalEvent: { key: "Escape" } });
    assert.equal(first.open, false);
    assert.equal(calls.fitBounds.bounds, "safe-marker-bounds");
    assert.equal(calls.fitBounds.options.padding[0], 20);
    assert.equal(calls.fitBounds.options.padding[1], 20);
    assert.equal(calls.fitBounds.options.maxZoom, 13);
    assert.equal(status.textContent, "The map shows 2 simulated demo markers.");
    calls.tileError();
    assert.equal(status.textContent, "The map shows 2 simulated demo markers. Some background map tiles are unavailable.");
}

{
    const { calls, status } = renderResultMap({ markerJson: "not JSON" });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The simulated marker map cannot be rendered safely.");
}

{
    const { calls, status } = renderResultMap({ markerJson: "" });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The simulated marker map cannot be rendered safely.");
}

{
    const { calls, status } = renderResultMap({ markerJson: "[]" });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The simulated marker map cannot be rendered safely.");
}

{
    const { calls, status } = renderResultMap({ markerJson: "{}" });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The simulated marker map cannot be rendered safely.");
}

{
    const unsafeMarkers = JSON.stringify([
        {
            id: "marker-demo-001",
            latitude: 91,
            longitude: 10.003,
            label: "Simulated demo marker"
        }
    ]);
    const { calls, status } = renderResultMap({ markerJson: unsafeMarkers });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The simulated marker map cannot be rendered safely.");
}

{
    const duplicateMarkers = JSON.stringify([
        {
            id: "marker-demo-001",
            latitude: 56.004,
            longitude: 10.003,
            label: "Simulated demo marker"
        },
        {
            id: "marker-demo-001",
            latitude: 56.006,
            longitude: 10.007,
            label: "Simulated demo marker"
        }
    ]);
    const { calls, status } = renderResultMap({ markerJson: duplicateMarkers });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The simulated marker map cannot be rendered safely.");
}

{
    const { calls, status } = renderResultMap({ markerJson: safeMarkers, leafletAvailable: false });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The simulated marker map is unavailable.");
}

{
    const { calls, status } = renderResultMap({ markerJson: safeMarkers, mapHelperAvailable: false });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The simulated marker map is unavailable.");
}

{
    const { calls, status } = renderResultMap({
        markerJson: safeMarkers,
        mapAvailable: false,
        statusAvailable: false
    });

    assert.equal(calls.maps.length, 0);
    assert.equal(status, null);
}

{
    const validPolygon = JSON.stringify({
        type: "Polygon",
        coordinates: [[[10, 56], [10.01, 56], [10.01, 56.01], [10, 56]]]
    });
    const { calls, status } = renderSelectionReviewMap({ aoiGeoJson: validPolygon });

    assert.equal(calls.maps.length, 1);
    assert.equal(calls.polygons.length, 1);
    assert.equal(calls.polygons[0].coordinates[0][0], 56);
    assert.equal(calls.polygons[0].coordinates[0][1], 10);
    assert.equal(calls.fitBounds.bounds, "safe-selection-bounds");
    assert.equal(status.textContent, "The selected area is shown on this read-only map.");
    calls.tileError();
    assert.equal(status.textContent, "The selected area is shown on this read-only map. Some background map tiles are unavailable.");
}

{
    const { calls, status } = renderSelectionReviewMap({ aoiGeoJson: "not JSON" });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The selected area cannot be rendered safely.");
}

{
    const { calls, status } = renderSelectionReviewMap({ aoiGeoJson: "{}" });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The selected area cannot be rendered safely.");
}

{
    const { calls, status } = renderSelectionReviewMap({
        aoiGeoJson: "{}",
        mapHelperAvailable: false
    });

    assert.equal(calls.maps.length, 0);
    assert.equal(status.textContent, "The selected area map is unavailable.");
}

{
    const { calls, status } = renderResultMap({
        markerJson: safeMarkers,
        statusAvailable: false
    });

    assert.equal(calls.maps.length, 0);
    assert.equal(status, null);
}
