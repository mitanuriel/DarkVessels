import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import vm from "node:vm";

const homeMapPath = resolve("src/DarkVessels.Web/wwwroot/js/home-map.js");
const homeMapScript = readFileSync(homeMapPath, "utf8");

function renderHomeMap({ leafletAvailable = true, mapAvailable = true, fallbackAvailable = true } = {}) {
    const calls = {
        maps: [],
        tileErrors: [],
        tiles: []
    };
    const mapElement = mapAvailable ? {} : null;
    const fallback = fallbackAvailable ? { textContent: "Static map description remains available." } : null;
    const map = {
        setView(center, zoom) {
            calls.view = { center, zoom };
            return map;
        }
    };
    const leaflet = {
        map(element, options) {
            calls.maps.push({ element, options });
            calls.mapInstance = map;
            return map;
        },
        tileLayer(url, options) {
            calls.tiles.push({ options, url });
            const tiles = {
                addTo(target) {
                    calls.tileTarget = target;
                    return tiles;
                },
                once(eventName, callback) {
                    calls.tileErrors.push({ callback, eventName });
                    return tiles;
                }
            };

            return tiles;
        }
    };
    const document = {
        getElementById(id) {
            return id === "home-map"
                ? mapElement
                : id === "home-map-fallback"
                    ? fallback
                    : null;
        }
    };

    vm.runInNewContext(homeMapScript, {
        document,
        window: leafletAvailable ? { L: leaflet } : {}
    }, { filename: homeMapPath });

    return { calls, fallback };
}

{
    const { calls, fallback } = renderHomeMap();

    assert.equal(calls.maps.length, 1);
    assert.equal(calls.view.center[0], 20);
    assert.equal(calls.view.center[1], 0);
    assert.equal(calls.view.zoom, 2);
    assert.equal(calls.maps[0].options.zoomControl, false);
    assert.equal(calls.maps[0].options.dragging, false);
    assert.equal(calls.maps[0].options.scrollWheelZoom, false);
    assert.equal(calls.maps[0].options.doubleClickZoom, false);
    assert.equal(calls.maps[0].options.boxZoom, false);
    assert.equal(calls.maps[0].options.keyboard, false);
    assert.equal(calls.maps[0].options.touchZoom, false);
    assert.equal(calls.tiles[0].url, "https://tile.openstreetmap.org/{z}/{x}/{y}.png");
    assert.equal(calls.tiles[0].options.maxZoom, 19);
    assert.equal(calls.tileTarget, calls.mapInstance);
    assert.equal(calls.tileErrors[0].eventName, "tileerror");
    assert.equal(
        fallback.textContent,
        "A global map overview is available. This public page contains no catalogue or protected data."
    );
    assert.doesNotMatch(fallback.textContent, /buyer-a|org-alpha|fixture-s1|checkout|order/i);

    calls.tileErrors[0].callback();

    assert.equal(
        fallback.textContent,
        "The global map tiles are unavailable. The demonstration description and navigation remain available."
    );
}

{
    const { calls, fallback } = renderHomeMap({ leafletAvailable: false });

    assert.equal(calls.maps.length, 0);
    assert.equal(fallback.textContent, "Static map description remains available.");
}

{
    assert.doesNotThrow(() => renderHomeMap({ mapAvailable: false }));
    assert.doesNotThrow(() => renderHomeMap({ fallbackAvailable: false }));
}
