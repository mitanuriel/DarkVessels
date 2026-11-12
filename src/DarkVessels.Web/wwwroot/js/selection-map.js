(() => {
    "use strict";

    const mapElement = document.getElementById("selection-map");
    const stage = document.getElementById("selection-map-stage");
    const form = document.getElementById("selection-draft-form");
    const aoiInput = document.getElementById("Input_AoiGeoJson");
    const startDateInput = document.getElementById("Input_StartDate");
    const endDateInput = document.getElementById("Input_EndDate");
    const status = document.getElementById("selection-map-status");
    const requestReadiness = document.getElementById("selection-request-readiness");
    const collectionPicker = document.getElementById("selection-collection-picker");
    const areaActions = document.getElementById("selection-area-actions");
    const mapReviewDraftButton = document.getElementById("selection-map-review-draft");
    const requestReviewDraftButton = document.getElementById("selection-request-review-draft");
    const demoSelectionButton = document.getElementById("selection-load-demo-request");
    const clearAreaButton = document.getElementById("selection-map-clear-area");
    const confirmationCard = document.getElementById("selection-map-draft-confirmation");
    const confirmationDates = document.getElementById("selection-map-confirmation-dates");
    const confirmationCollections = document.getElementById("selection-map-confirmation-collections");
    const confirmDraftButton = document.getElementById("selection-map-confirm-draft");
    const editDraftButton = document.getElementById("selection-map-edit-draft");
    const alternativeInput = document.getElementById("selection-map-alternative");
    const alternativeConfirmDraftButton = document.getElementById("selection-map-alternative-confirm-draft");
    const collectionInputs = [...document.querySelectorAll('input[name="Input.Collections"]')];

    if (!mapElement || !stage || !form || !aoiInput || !startDateInput || !endDateInput || !status || !requestReadiness || !collectionPicker ||
        !areaActions || !mapReviewDraftButton || !requestReviewDraftButton || !demoSelectionButton || !clearAreaButton ||
        !confirmationCard || !confirmationDates || !confirmationCollections || !confirmDraftButton ||
        !editDraftButton || !alternativeInput || !alternativeConfirmDraftButton || !window.L) {
        return;
    }

    const worldBounds = [
        [-85.05112878, -180],
        [85.05112878, 180]
    ];
    const initialOperatingCentre = [35, -10];
    const minimumOperatingZoom = 3;
    const demoSelection = {
        points: [
            { latitude: 56, longitude: 10 },
            { latitude: 56, longitude: 10.01 },
            { latitude: 56.01, longitude: 10.01 },
            { latitude: 56.01, longitude: 10 }
        ],
        startDate: "2024-09-09",
        endDate: "2024-10-09",
        collections: ["sentinel-1"]
    };
    const map = window.L.map(mapElement, {
        minZoom: minimumOperatingZoom,
        maxZoom: 19,
        maxBounds: worldBounds,
        maxBoundsViscosity: 1,
        bounceAtZoomLimits: false,
        worldCopyJump: false
    }).setView(initialOperatingCentre, minimumOperatingZoom);
    window.L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
        minZoom: minimumOperatingZoom,
        maxZoom: 19,
        noWrap: true,
        bounds: worldBounds,
        attribution: "&copy; <a href=\"https://www.openstreetmap.org/copyright\">OpenStreetMap</a>"
    }).addTo(map);

    const vertices = window.L.layerGroup().addTo(map);
    let polygonLayer = null;
    let points = [];

    const normaliseCoordinate = coordinate => Number(coordinate.toFixed(6));
    const hasArea = () => points.length >= 3;
    const selectedCollections = () => collectionInputs
        .filter(input => input.checked)
        .map(input => input.value);
    const hasRequestDetails = () => Boolean(startDateInput.value && endDateInput.value && selectedCollections().length > 0);
    const isReadyForReview = () => hasArea() && hasRequestDetails();

    const missingRequestDetails = () => [
        !startDateInput.value && { label: "a start date", input: startDateInput },
        !endDateInput.value && { label: "an end date", input: endDateInput },
        selectedCollections().length === 0 && { label: "a collection", input: collectionPicker }
    ].filter(Boolean);

    const setMissingControl = (element, isMissing) => {
        element.classList?.toggle?.("selection-control--missing", isMissing);
        element.setAttribute?.("aria-invalid", isMissing ? "true" : "false");
    };

    const clearMissingRequestDetails = () => {
        setMissingControl(startDateInput, false);
        setMissingControl(endDateInput, false);
        setMissingControl(collectionPicker, false);
    };

    const resetRenderedLayers = () => {
        vertices.clearLayers();

        if (polygonLayer) {
            map.removeLayer(polygonLayer);
            polygonLayer = null;
        }
    };

    const setAreaActionsVisibility = ready => {
        areaActions.hidden = !ready;
        areaActions.open = ready;
    };

    const closeDraftConfirmation = () => {
        confirmationCard.hidden = true;
        confirmDraftButton.disabled = true;
    };

    const updateReviewAvailability = () => {
        const ready = isReadyForReview();
        mapReviewDraftButton.disabled = !hasArea();
        requestReviewDraftButton.disabled = !ready;

        if (!ready) {
            closeDraftConfirmation();
        }

        return ready;
    };

    const updateRequestStatus = () => {
        if (!hasArea()) {
            status.textContent = points.length === 0
                ? "Use the map to add at least three points, or open the alternative area input."
                : `Add ${3 - points.length} more point${3 - points.length === 1 ? "" : "s"} to draw an area.`;
            requestReadiness.textContent = "Select an area, dates, and a collection to purchase data. You can also load a known fixture example to explore the complete purchase flow.";
            return;
        }

        status.textContent = isReadyForReview()
            ? "Area and request details are ready. Purchase data to continue."
            : "Area selected. Choose an observation range and at least one collection, then purchase data.";
        requestReadiness.textContent = isReadyForReview()
            ? "Area and request details are ready. Review them before continuing to purchase."
            : "Area selected. The Purchase data action will show which request details still need attention.";
    };

    const positionAreaActions = () => {
        if (areaActions.hidden || !hasArea() || !map.latLngToContainerPoint) {
            return;
        }

        const centre = points.reduce(
            (total, point) => ({
                latitude: total.latitude + point.latitude,
                longitude: total.longitude + point.longitude
            }),
            { latitude: 0, longitude: 0 });
        const point = map.latLngToContainerPoint([
            centre.latitude / points.length,
            centre.longitude / points.length
        ]);
        if (!point || !Number.isFinite(point.x) || !Number.isFinite(point.y)) {
            return;
        }

        const horizontalPadding = 160;
        const verticalPadding = 170;
        const width = mapElement.clientWidth;
        const height = mapElement.clientHeight;
        const left = Number.isFinite(width) && width > horizontalPadding * 2
            ? Math.min(Math.max(point.x, horizontalPadding), width - horizontalPadding)
            : point.x;
        const top = Number.isFinite(height) && height > verticalPadding * 2
            ? Math.min(Math.max(point.y, verticalPadding), height - verticalPadding)
            : point.y;

        areaActions.style.left = `${left}px`;
        areaActions.style.top = `${top}px`;
    };

    const render = () => {
        closeDraftConfirmation();
        resetRenderedLayers();

        points.forEach((point, index) => {
            window.L.circleMarker([point.latitude, point.longitude], {
                radius: 5,
                color: "#1f5a94",
                fillOpacity: 1
            })
                .bindTooltip(`Vertex ${index + 1}`)
                .addTo(vertices);
        });

        if (hasArea()) {
            polygonLayer = window.L.polygon(
                points.map(point => [point.latitude, point.longitude]),
                { color: "#1f5a94" })
                .addTo(map);

            const coordinates = points.map(point => [point.longitude, point.latitude]);
            coordinates.push([...coordinates[0]]);
            aoiInput.value = JSON.stringify({ type: "Polygon", coordinates: [coordinates] });
            setAreaActionsVisibility(true);
            positionAreaActions();
        } else {
            aoiInput.value = "";
            setAreaActionsVisibility(false);
        }

        updateReviewAvailability();
        updateRequestStatus();
    };

    const showDraftConfirmation = () => {
        if (!hasArea()) {
            updateReviewAvailability();
            updateRequestStatus();
            return;
        }

        const missingDetails = missingRequestDetails();
        if (missingDetails.length > 0) {
            closeDraftConfirmation();
            missingDetails.forEach(detail => setMissingControl(detail.input, true));
            const missingLabels = missingDetails.map(detail => detail.label).join(", ");
            const message = `Before you can purchase data, add ${missingLabels}.`;
            requestReadiness.textContent = message;
            status.textContent = message;
            missingDetails[0].input.focus?.();
            return;
        }

        clearMissingRequestDetails();
        confirmationDates.textContent = `${startDateInput.value} to ${endDateInput.value}`;
        confirmationCollections.textContent = selectedCollections().join(", ");
        confirmationCard.hidden = false;
        confirmDraftButton.disabled = false;
        status.textContent = "Review the selected area, dates, and collections. Continue to purchase without creating an order.";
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

    const clearArea = () => {
        points = [];
        render();
    };

    const loadDemoSelection = () => {
        points = demoSelection.points.map(point => ({ ...point }));
        startDateInput.value = demoSelection.startDate;
        endDateInput.value = demoSelection.endDate;
        collectionInputs.forEach(input => {
            input.checked = demoSelection.collections.includes(input.value);
        });
        alternativeInput.open = false;
        render();
        map.fitBounds([
            [56, 10],
            [56.01, 10.01]
        ], { padding: [48, 48], maxZoom: 13 });
    };

    const synchroniseGeoJsonInput = () => {
        if (!aoiInput.value.trim()) {
            clearArea();
            return;
        }

        if (!loadExistingPolygon()) {
            points = [];
            resetRenderedLayers();
            setAreaActionsVisibility(false);
            updateReviewAvailability();
            alternativeInput.open = true;
            status.textContent = "The GeoJSON area could not be drawn. Correct the alternative area input.";
            return;
        }

        alternativeInput.open = false;
        render();
    };

    stage.classList.add("selection-map-stage--enhanced");
    alternativeInput.open = false;
    demoSelectionButton.hidden = false;
    alternativeConfirmDraftButton.type = "button";
    alternativeConfirmDraftButton.textContent = "Purchase data";
    map.on("click", event => {
        points.push({
            latitude: normaliseCoordinate(event.latlng.lat),
            longitude: normaliseCoordinate(event.latlng.lng)
        });
        render();
    });
    map.on("move zoom", positionAreaActions);
    clearAreaButton.addEventListener("click", clearArea);
    demoSelectionButton.addEventListener("click", loadDemoSelection);
    mapReviewDraftButton.addEventListener("click", showDraftConfirmation);
    requestReviewDraftButton.addEventListener("click", showDraftConfirmation);
    alternativeConfirmDraftButton.addEventListener("click", () => {
        synchroniseGeoJsonInput();
        showDraftConfirmation();
    });
    editDraftButton.addEventListener("click", () => {
        closeDraftConfirmation();
        updateRequestStatus();
    });
    [startDateInput, endDateInput, ...collectionInputs].forEach(input => {
        input.addEventListener("change", () => {
            closeDraftConfirmation();
            clearMissingRequestDetails();
            updateReviewAvailability();
            updateRequestStatus();
        });
    });
    aoiInput.addEventListener("change", synchroniseGeoJsonInput);
    aoiInput.addEventListener("input", closeDraftConfirmation);
    form.addEventListener("submit", event => {
        if (!confirmationCard.hidden && !confirmDraftButton.disabled) {
            return;
        }

        event.preventDefault();
        showDraftConfirmation();
    });

    if (!loadExistingPolygon()) {
        setAreaActionsVisibility(false);
        updateReviewAvailability();
        alternativeInput.open = true;
        status.textContent = "The submitted area could not be drawn. Correct the alternative area input or draw a new area.";
        return;
    }

    render();
})();
