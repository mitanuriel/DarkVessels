import assert from "node:assert/strict";
import { readFileSync } from "node:fs";
import { resolve } from "node:path";
import vm from "node:vm";

const selectionMapPath = resolve("src/DarkVessels.Web/wwwroot/js/selection-map.js");
const selectionMapScript = readFileSync(selectionMapPath, "utf8");
const validAoi = JSON.stringify({
    type: "Polygon",
    coordinates: [[[10, 56], [10.01, 56], [10.01, 56.01], [10, 56]]]
});

function createElement({ hidden = false, open = false, value = "", type = "", checked = false, disabled = false } = {}) {
    const listeners = new Map();
    const attributes = new Map();
    const element = {
        hidden,
        open,
        checked,
        disabled,
        dataset: {},
        style: {},
        textContent: "",
        type,
        value,
        classList: {
            values: new Set(),
            add(valueToAdd) {
                element.classList.values.add(valueToAdd);
            },
            toggle(valueToToggle, force) {
                if (force) {
                    element.classList.values.add(valueToToggle);
                } else {
                    element.classList.values.delete(valueToToggle);
                }
            },
            contains(valueToFind) {
                return element.classList.values.has(valueToFind);
            },
            remove(valueToRemove) {
                element.classList.values.delete(valueToRemove);
            }
        },
        focus() {
            element.focusCount = (element.focusCount ?? 0) + 1;
        },
        addEventListener(type, listener) {
            listeners.set(type, listener);
        },
        setAttribute(name, value) {
            attributes.set(name, String(value));
        },
        getAttribute(name) {
            return attributes.get(name) ?? null;
        },
        dispatch(type, event = {}) {
            listeners.get(type)?.(event);
        }
    };

    return element;
}

function renderSelectionMap({
    leafletAvailable = true,
    areaActionsAvailable = true,
    initialAoi = "",
    initialStartDate = "",
    initialEndDate = "",
    initialCollections = [],
    serverAoiError = "",
    serverEndDateError = ""
} = {}) {
    const calls = { mapEvents: new Map(), polygonCount: 0 };
    const mapElement = createElement();
    const aoiInput = createElement({ value: initialAoi });
    aoiInput.dataset.serverInvalid = serverAoiError ? "true" : "false";
    const aoiValidation = createElement();
    aoiValidation.textContent = serverAoiError;
    const status = createElement();
    const basemapStatus = createElement();
    basemapStatus.textContent = "Map unavailable. Use Alternative area input.";
    const requestReadiness = createElement();
    const collectionPicker = createElement();
    const areaActions = areaActionsAvailable ? createElement({ hidden: true }) : null;
    const clearAreaButton = createElement();
    const alternativeInput = createElement({ open: Boolean(serverAoiError) });
    const alternativeConfirmDraftButton = createElement({ type: "submit" });
    const startDateInput = createElement({ value: initialStartDate });
    const endDateInput = createElement({ value: initialEndDate });
    const startDateValidation = createElement();
    const endDateValidation = createElement();
    endDateValidation.textContent = serverEndDateError;
    const collectionsValidation = createElement();
    const collectionInputs = [
        createElement({ value: "sentinel-1", checked: initialCollections.includes("sentinel-1") }),
        createElement({ value: "sentinel-2", checked: initialCollections.includes("sentinel-2") })
    ];
    const mapReviewDraftButton = createElement();
    const requestReviewDraftButton = createElement();
    const demoSelectionButton = createElement();
    const confirmationCard = createElement({ hidden: true });
    const confirmationDates = createElement();
    const confirmationCollections = createElement();
    const editDraftButton = createElement();
    const confirmDraftButton = createElement();
    const form = createElement();
    form.dataset.maximumInclusiveDays = "31";
    const stage = createElement();
    const tool = createElement({ value: "polygon" });
    const square = createElement({ checked: true });
    const cancel = createElement();
    const hint = createElement();
    const map = {
        project([lat, lng]) { return { x: lng * 10, y: -lat * 20 }; },
        unproject([x, y]) { return { lat: -y / 20, lng: x / 10 }; },
        removeLayer() {},
        on(eventName, callback) {
            eventName.split(" ").forEach(name => calls.mapEvents.set(name, callback));
        },
        setView(centre, zoom) {
            calls.initialView = { latitude: centre[0], longitude: centre[1], zoom };
            return map;
        },
        latLngToContainerPoint() {
            return { x: 320, y: 240 };
        },
        fitBounds(bounds) {
            calls.fitBounds = bounds;
            return map;
        }
    };
    const leaflet = {
        map(_element, options) {
            calls.mapOptions = options;
            return map;
        },
        tileLayer(_url, options) {
            calls.tileOptions = options;
            return {
                once(event, callback) {
                    assert.equal(event, "tileerror");
                    calls.tileError = callback;
                    return this;
                },
                addTo() {}
            };
        },
        layerGroup() {
            return {
                addTo() {
                    return this;
                },
                clearLayers() {}
            };
        },
        circleMarker() {
            return {
                bindTooltip() {
                    return this;
                },
                addTo() {
                    return this;
                }
            };
        },
        polygon(coords) {
            calls.outline = JSON.parse(JSON.stringify(coords));
            calls.polygonCount++;
            return {
                addTo() {
                    return this;
                }
            };
        }
    };
    const elements = {
        "selection-tool": tool,
        "selection-square": square,
        "selection-cancel": cancel,
        "selection-hint": hint,
        "selection-tools": createElement(),
        "selection-map": mapElement,
        "selection-draft-form": form,
        Input_AoiGeoJson: aoiInput,
        "selection-aoi-validation": aoiValidation,
        "selection-map-status": status,
        "selection-basemap-status": basemapStatus,
        "selection-request-readiness": requestReadiness,
        "selection-collection-picker": collectionPicker,
        "selection-area-actions": areaActions,
        "selection-map-clear-area": clearAreaButton,
        "selection-map-alternative": alternativeInput,
        "selection-map-alternative-confirm-draft": alternativeConfirmDraftButton,
        Input_StartDate: startDateInput,
        Input_EndDate: endDateInput,
        "selection-start-date-validation": startDateValidation,
        "selection-end-date-validation": endDateValidation,
        "selection-collections-validation": collectionsValidation,
        "selection-map-review-draft": mapReviewDraftButton,
        "selection-request-review-draft": requestReviewDraftButton,
        "selection-load-demo-request": demoSelectionButton,
        "selection-map-draft-confirmation": confirmationCard,
        "selection-map-confirmation-dates": confirmationDates,
        "selection-map-confirmation-collections": confirmationCollections,
        "selection-map-edit-draft": editDraftButton,
        "selection-map-confirm-draft": confirmDraftButton,
        "selection-map-stage": stage
    };
    const document = {
        getElementById(id) {
            return elements[id] ?? null;
        },
        querySelectorAll(selector) {
            return selector === 'input[name="Input.Collections"]' ? collectionInputs : [];
        }
    };

    vm.runInNewContext(selectionMapScript, {
        document,
        window: leafletAvailable ? { L: leaflet } : {}
    }, { filename: selectionMapPath });

    return {
        tool, square, cancel, hint,
        aoiInput,
        basemapStatus,
        alternativeInput,
        alternativeConfirmDraftButton,
        areaActions,
        calls,
        clearAreaButton,
        collectionInputs,
        confirmationCard,
        confirmationCollections,
        confirmationDates,
        confirmDraftButton,
        editDraftButton,
        demoSelectionButton,
        mapElement,
        mapReviewDraftButton,
        requestReviewDraftButton,
        requestReadiness,
        collectionPicker,
        startDateInput,
        endDateInput,
        endDateValidation,
        form,
        stage,
        status
    };
}

{
    const view = renderSelectionMap();

    view.demoSelectionButton.dispatch("click");

    const demoGeometry = JSON.parse(view.aoiInput.value);
    assert.deepEqual(demoGeometry.coordinates, [[
        [10, 56], [10.01, 56], [10.01, 56.01], [10, 56.01], [10, 56]
    ]]);
    assert.equal(view.startDateInput.value, "2024-09-09");
    assert.equal(view.endDateInput.value, "2024-10-09");
    assert.equal(view.collectionInputs[0].checked, true);
    assert.equal(view.collectionInputs[1].checked, false);
    assert.equal(view.requestReviewDraftButton.disabled, false);
    assert.equal(view.confirmationCard.hidden, true);
    assert.equal(JSON.stringify(view.calls.fitBounds), JSON.stringify([[56, 10], [56.01, 10.01]]));
    assert.match(view.status.textContent, /ready/i);
}

{
    const view = renderSelectionMap();

    assert.equal(view.areaActions.hidden, true);
    assert.equal(view.areaActions.open, false);
    assert.equal(view.alternativeInput.open, false);
    assert.deepEqual(view.calls.initialView, { latitude: 35, longitude: -10, zoom: 3 });
    assert.equal(view.calls.mapOptions.minZoom, 3);
    assert.equal(view.calls.mapOptions.maxZoom, 19);
    assert.equal(view.calls.mapOptions.maxBoundsViscosity, 1);
    assert.equal(view.calls.tileOptions.noWrap, true);
    assert.equal(view.mapReviewDraftButton.disabled, true);
    assert.equal(view.requestReviewDraftButton.disabled, true);
    assert.equal(view.confirmationCard.hidden, true);
    assert.equal(view.confirmDraftButton.disabled, true);
    assert.equal(view.alternativeConfirmDraftButton.type, "button");
    assert.equal(view.alternativeConfirmDraftButton.textContent, "Purchase data");
    assert.equal(view.stage.classList.values.has("selection-map-stage--enhanced"), true);
    assert.match(view.status.textContent, /at least three points/i);

    view.calls.mapEvents.get("click")({ latlng: { lat: 56, lng: 10 } });
    assert.equal(view.status.textContent, "Add 2 more points to draw an area.");
    view.calls.mapEvents.get("click")({ latlng: { lat: 56.1, lng: 10.1 } });
    assert.equal(view.status.textContent, "Add 1 more point to draw an area.");

    assert.equal(view.areaActions.hidden, true);
    assert.equal(view.calls.polygonCount, 0);

    view.calls.mapEvents.get("click")({ latlng: { lat: 56.2, lng: 10.2 } });

    assert.equal(view.areaActions.hidden, false);
    assert.equal(view.areaActions.open, true);
    assert.equal(view.calls.polygonCount, 1);
    assert.equal(view.areaActions.style.left, "320px");
    assert.equal(view.areaActions.style.top, "240px");
    assert.match(view.aoiInput.value, /"type":"Polygon"/);
    assert.match(view.status.textContent, /choose an observation range/i);
    assert.equal(view.mapReviewDraftButton.disabled, false);

    view.mapReviewDraftButton.dispatch("click");

    assert.equal(view.confirmationCard.hidden, true);
    assert.match(view.requestReadiness.textContent, /start date, an end date, a collection/i);
    assert.equal(view.startDateInput.classList.values.has("selection-control--missing"), true);
    assert.equal(view.endDateInput.classList.values.has("selection-control--missing"), true);
    assert.equal(view.collectionPicker.classList.values.has("selection-control--missing"), true);
    assert.equal(view.startDateInput.focusCount, 1);

    view.startDateInput.value = "2026-10-27";
    view.endDateInput.value = "2026-11-09";
    view.collectionInputs[0].checked = true;
    view.startDateInput.dispatch("change");
    view.endDateInput.dispatch("change");
    view.collectionInputs[0].dispatch("change");

    assert.equal(view.mapReviewDraftButton.disabled, false);
    assert.equal(view.requestReviewDraftButton.disabled, false);

    view.requestReviewDraftButton.dispatch("click");

    assert.equal(view.confirmationCard.hidden, false);
    assert.equal(view.confirmationDates.textContent, "2026-10-27 to 2026-11-09");
    assert.equal(view.confirmationCollections.textContent, "sentinel-1");
    assert.equal(view.confirmDraftButton.disabled, false);
    assert.match(view.status.textContent, /continue to purchase/i);

    view.editDraftButton.dispatch("click");

    assert.equal(view.confirmationCard.hidden, true);
    assert.equal(view.confirmDraftButton.disabled, true);

    view.mapReviewDraftButton.dispatch("click");
    assert.equal(view.confirmationCard.hidden, false);
    view.endDateInput.value = "2026-11-10";
    view.endDateInput.dispatch("change");
    assert.equal(view.confirmationCard.hidden, true);
    assert.equal(view.confirmDraftButton.disabled, true);

    view.mapReviewDraftButton.dispatch("click");
    assert.equal(view.confirmationCard.hidden, false);
    view.calls.mapEvents.get("click")({ latlng: { lat: 56.3, lng: 10.3 } });
    assert.equal(view.confirmationCard.hidden, true);

    view.clearAreaButton.dispatch("click");

    assert.equal(view.areaActions.hidden, true);
    assert.equal(view.areaActions.open, false);
    assert.equal(view.aoiInput.value, "");
    assert.equal(view.mapReviewDraftButton.disabled, true);
    assert.equal(view.requestReviewDraftButton.disabled, true);
    assert.match(view.status.textContent, /at least three points/i);

    let submitWasPrevented = false;
    view.form.dispatch("submit", {
        preventDefault() {
            submitWasPrevented = true;
        }
    });

    assert.equal(submitWasPrevented, true);
}

{
    const view = renderSelectionMap();
    view.aoiInput.value = validAoi;

    view.aoiInput.dispatch("change");

    assert.equal(view.areaActions.hidden, false);
    assert.equal(view.areaActions.open, true);
    assert.equal(view.calls.polygonCount, 1);
    assert.match(view.status.textContent, /choose an observation range/i);

    view.startDateInput.value = "2026-10-27";
    view.endDateInput.value = "2026-11-09";
    view.collectionInputs[0].checked = true;
    view.startDateInput.dispatch("change");
    view.endDateInput.dispatch("change");
    view.collectionInputs[0].dispatch("change");
    view.alternativeConfirmDraftButton.dispatch("click");

    assert.equal(view.confirmationCard.hidden, false);
    assert.equal(view.confirmDraftButton.disabled, false);
}

{
    const view = renderSelectionMap({
        initialAoi: validAoi,
        initialStartDate: "2026-06-23",
        initialEndDate: "2026-10-27",
        initialCollections: ["sentinel-1"],
        serverEndDateError: "Choose a date range of 31 days or fewer, including both dates."
    });

    assert.equal(view.mapReviewDraftButton.disabled, false);
    assert.equal(view.requestReviewDraftButton.disabled, true);
    assert.equal(view.confirmationCard.hidden, true);
    assert.match(view.requestReadiness.textContent, /31 days or fewer/i);

    view.mapReviewDraftButton.dispatch("click");

    assert.equal(view.confirmationCard.hidden, true);
    assert.equal(view.confirmDraftButton.disabled, true);
    assert.equal(view.endDateInput.classList.contains("selection-control--missing"), true);
    assert.equal(view.endDateInput.getAttribute("aria-invalid"), "true");
    assert.equal(view.endDateInput.focusCount, 1);

    let submitWasPrevented = false;
    view.form.dispatch("submit", {
        preventDefault() {
            submitWasPrevented = true;
        }
    });
    assert.equal(submitWasPrevented, true);

    view.startDateInput.value = "2026-09-27";
    view.startDateInput.dispatch("change");

    assert.equal(view.requestReviewDraftButton.disabled, false);
    assert.equal(view.endDateValidation.textContent, "");
    assert.equal(view.endDateInput.classList.contains("selection-control--missing"), false);
    view.requestReviewDraftButton.dispatch("click");
    assert.equal(view.confirmationCard.hidden, false);
    assert.equal(view.confirmDraftButton.disabled, false);
}

{
    const view = renderSelectionMap({
        initialAoi: validAoi,
        initialStartDate: "2026-10-27",
        initialEndDate: "2026-10-26",
        initialCollections: ["sentinel-1"]
    });

    assert.equal(view.requestReviewDraftButton.disabled, true);
    view.mapReviewDraftButton.dispatch("click");
    assert.equal(view.confirmationCard.hidden, true);
    assert.match(view.requestReadiness.textContent, /must not precede/i);
    assert.equal(view.endDateInput.focusCount, 1);
}

{
    const view = renderSelectionMap({
        initialAoi: validAoi,
        initialStartDate: "2026-02-30",
        initialEndDate: "2026-03-01",
        initialCollections: ["sentinel-1"]
    });

    assert.equal(view.requestReviewDraftButton.disabled, true);
    view.mapReviewDraftButton.dispatch("click");
    assert.equal(view.confirmationCard.hidden, true);
    assert.match(view.requestReadiness.textContent, /valid start date/i);
    assert.equal(view.startDateInput.focusCount, 1);
}

{
    const view = renderSelectionMap({
        initialAoi: validAoi,
        initialStartDate: "2026-09-27",
        initialEndDate: "2026-10-27",
        initialCollections: ["sentinel-1"],
        serverAoiError: "The selected area is too large for this request."
    });

    assert.equal(view.alternativeInput.open, true);
    assert.equal(view.mapReviewDraftButton.disabled, false);
    assert.equal(view.requestReviewDraftButton.disabled, true);
    view.mapReviewDraftButton.dispatch("click");
    assert.equal(view.confirmationCard.hidden, true);
    assert.equal(view.aoiInput.focusCount, 1);
    assert.match(view.requestReadiness.textContent, /too large/i);
}

{
    const view = renderSelectionMap({ leafletAvailable: false });

    assert.match(view.basemapStatus.textContent, /Alternative area input/);
    assert.equal(view.alternativeConfirmDraftButton.type, "submit");
    assert.equal(view.areaActions.hidden, true);
    assert.equal(view.areaActions.open, false);
    assert.equal(view.alternativeInput.open, false);
}

{
    assert.doesNotThrow(() => renderSelectionMap({ areaActionsAvailable: false }));
}

assert.doesNotMatch(selectionMapScript, /\.submit\s*\(|(?:window\.)?location(?:\.|\s*=)|\/checkout/);
assert.doesNotMatch(selectionMapScript, /selection-map-undo/);

{
    const view = renderSelectionMap();
    assert.equal(view.basemapStatus.textContent, "");
    view.calls.tileError();
    assert.match(view.basemapStatus.textContent, /tiles are unavailable/);
    assert.match(view.status.textContent, /at least three points/);
}

// AT-RECT-01..03. Unequal projection scales catch snapping in degrees.
function rectangleView(locked = true) {
    const view = renderSelectionMap({
        initialStartDate: "2024-09-09", initialEndDate: "2024-10-09", initialCollections: ["sentinel-1"]
    });
    view.tool.value = "rectangle";
    view.tool.dispatch("change");
    view.square.checked = locked;
    view.point = (lng, lat, name = "click") => view.calls.mapEvents.get(name)({ latlng: { lng, lat } });
    return view;
}

for (const [x, y, expectedX, expectedY] of [
    [19, -8, 16, -8], [1, -2, 4, -2], [13, -1, 13, -3.5], [7, -9, 7, -6.5]
]) {
    const v = rectangleView();
    v.point(10, -5);
    assert.equal(v.tool.disabled, true);
    assert.equal(v.square.disabled, true);
    assert.match(v.hint.textContent, /Choose the opposite corner/);
    v.point(x, y, "mousemove");
    assert.deepEqual(v.calls.outline, [[-5, 10], [-5, expectedX], [expectedY, expectedX], [expectedY, 10]]);
    assert.equal(v.aoiInput.value, "");
    assert.equal(v.areaActions.hidden, true);
    v.calls.mapEvents.get("move")();
    v.point(x, y);
    v.calls.mapEvents.get("zoom")();
    v.point(11, -7);
    assert.deepEqual(JSON.parse(v.aoiInput.value).coordinates, [
        [[10, -5], [expectedX, -5], [expectedX, expectedY], [10, expectedY], [10, -5]]
    ]);
    assert.equal(v.confirmationCard.hidden, true);
    v.clearAreaButton.dispatch("click");
    assert.equal(v.aoiInput.value, "");
    assert.equal(v.startDateInput.value, "2024-09-09");
    assert.equal(v.collectionInputs[0].checked, true);
}

{
    const v = rectangleView(false);
    v.point(4.021, 51.976);
    for (const [x, y] of [[4.021, 51.976], [4.021, 52], [5, 51.976]]) {
        v.point(x, y);
        assert.match(v.hint.textContent, /width and height/);
        assert.equal(v.requestReviewDraftButton.disabled, true);
    }
    v.point(4.0842, 51.9371);
    assert.deepEqual(JSON.parse(v.aoiInput.value).coordinates[0], [
        [4.021, 51.976], [4.0842, 51.976], [4.0842, 51.9371], [4.021, 51.9371], [4.021, 51.976]
    ]);
    v.mapReviewDraftButton.dispatch("click");
    assert.equal(v.confirmationCard.hidden, false);
    v.clearAreaButton.dispatch("click");
    v.point(4, 51);
    v.cancel.dispatch("click");
    assert.equal(v.tool.disabled, false);
    assert.equal(v.aoiInput.value, "");
    v.tool.value = "polygon";
    v.tool.dispatch("change");
    for (const point of [[0, 0], [1, 0], [1, 1], [0, 1]]) v.point(...point);
    assert.equal(JSON.parse(v.aoiInput.value).coordinates[0].length, 5);
}

{
    const v = rectangleView();
    v.demoSelectionButton.dispatch("click");
    v.clearAreaButton.dispatch("click");
    v.tool.value = "rectangle";
    v.tool.dispatch("change");
    v.point(10, 56);
    v.point(10.01, 56.01);
    assert.equal(v.areaActions.style.left, "");
    assert.equal(v.areaActions.style.top, "");
}
