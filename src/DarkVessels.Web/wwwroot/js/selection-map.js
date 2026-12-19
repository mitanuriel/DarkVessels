(() => {
    "use strict";

    const mapElement = document.getElementById("selection-map");
    const stage = document.getElementById("selection-map-stage");
    const form = document.getElementById("selection-draft-form");
    const aoiInput = document.getElementById("Input_AoiGeoJson");
    const startDateInput = document.getElementById("Input_StartDate");
    const endDateInput = document.getElementById("Input_EndDate");
    const startDateValidation = document.getElementById("selection-start-date-validation");
    const endDateValidation = document.getElementById("selection-end-date-validation");
    const status = document.getElementById("selection-map-status");
    const basemapStatus = document.getElementById("selection-basemap-status");
    const requestReadiness = document.getElementById("selection-request-readiness");
    const collectionPicker = document.getElementById("selection-collection-picker");
    const tools = document.getElementById("selection-tools");
    const tool = document.getElementById("selection-tool");
    const square = document.getElementById("selection-square");
    const cancel = document.getElementById("selection-cancel");
    const hint = document.getElementById("selection-hint");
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
    const aoiValidation = document.getElementById("selection-aoi-validation");
    const collectionsValidation = document.getElementById("selection-collections-validation");
    const collectionInputs = [...document.querySelectorAll('input[name="Input.Collections"]')];

    if (!mapElement || !stage || !form || !aoiInput || !startDateInput || !endDateInput || !status || !basemapStatus || !requestReadiness || !collectionPicker ||
        !tools || !tool || !square || !cancel || !hint || !areaActions || !mapReviewDraftButton || !requestReviewDraftButton || !clearAreaButton ||
        !confirmationCard || !confirmationDates || !confirmationCollections || !confirmDraftButton ||
        !editDraftButton || !alternativeInput || !alternativeConfirmDraftButton || !window.L) {
        return;
    }

    const maximumInclusiveDays = Number.parseInt(form.dataset.maximumInclusiveDays, 10);
    if (!Number.isInteger(maximumInclusiveDays) || maximumInclusiveDays <= 0) {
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
    basemapStatus.textContent = "";
    window.L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
        minZoom: minimumOperatingZoom,
        maxZoom: 19,
        noWrap: true,
        bounds: worldBounds,
        attribution: "&copy; <a href=\"https://www.openstreetmap.org/copyright\">OpenStreetMap</a>"
    }).once("tileerror", () => {
        basemapStatus.textContent = "Some background map tiles are unavailable. You can use Alternative area input.";
    }).addTo(map);

    const vertices = window.L.layerGroup().addTo(map);
    let polygonLayer = null;
    let points = [];
    let hasServerAoiError = aoiInput.dataset.serverInvalid === "true";

    const normaliseCoordinate = coordinate => Number(coordinate.toFixed(6));
    const hasArea = () => points.length >= 3;
    const rectangle = () => tool.value === "rectangle";
    const anchored = () => rectangle() && points.length === 1;
    const updateTools = () => {
        const started = points.length > 0;
        tool.disabled = started;
        square.disabled = started;
        tools.classList.toggle("rectangle", rectangle());
        stage.classList.toggle("rectangle-complete", rectangle() && hasArea());
        cancel.hidden = !started || hasArea();
        hint.textContent = anchored() ? "Choose the opposite corner." : "";
    };

    const selectedCollections = () => collectionInputs
        .filter(input => input.checked)
        .map(input => input.value);
    const isoDateDayNumber = value => {
        const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value);
        if (!match) {
            return null;
        }

        const year = Number(match[1]);
        const month = Number(match[2]);
        const day = Number(match[3]);
        if (year < 1 || year > 9999) {
            return null;
        }

        const parsed = new Date(0);
        parsed.setUTCHours(0, 0, 0, 0);
        parsed.setUTCFullYear(year, month - 1, day);
        if (parsed.getUTCFullYear() !== year ||
            parsed.getUTCMonth() !== month - 1 ||
            parsed.getUTCDate() !== day) {
            return null;
        }

        return Math.floor(parsed.getTime() / 86400000);
    };

    const requestDetailIssues = () => {
        const issues = [];
        const startDay = startDateInput.value ? isoDateDayNumber(startDateInput.value) : null;
        const endDay = endDateInput.value ? isoDateDayNumber(endDateInput.value) : null;

        if (!startDateInput.value) {
            issues.push({ label: "a start date", input: startDateInput });
        } else if (startDay === null) {
            issues.push({
                label: "a valid start date",
                input: startDateInput,
                message: "Enter a valid start date."
            });
        }

        if (!endDateInput.value) {
            issues.push({ label: "an end date", input: endDateInput });
        } else if (endDay === null) {
            issues.push({
                label: "a valid end date",
                input: endDateInput,
                message: "Enter a valid end date."
            });
        }

        if (startDay !== null && endDay !== null) {
            if (endDay < startDay) {
                issues.push({
                    label: "an end date on or after the start date",
                    input: endDateInput,
                    message: "The end date must not precede the start date."
                });
            } else if (endDay - startDay + 1 > maximumInclusiveDays) {
                issues.push({
                    label: `a date range of ${maximumInclusiveDays} days or fewer`,
                    input: endDateInput,
                    message: `Choose a date range of ${maximumInclusiveDays} days or fewer, including both dates.`
                });
            }
        }

        if (selectedCollections().length === 0) {
            issues.push({ label: "a collection", input: collectionPicker });
        }

        return issues;
    };

    const hasRequestDetails = () => requestDetailIssues().length === 0;
    const isReadyForReview = () => hasArea() && !hasServerAoiError && hasRequestDetails();

    const setMissingControl = (element, isMissing) => {
        element.classList?.toggle?.("selection-control--missing", isMissing);
        element.setAttribute?.("aria-invalid", isMissing ? "true" : "false");
    };

    const clearRenderedValidation = (element, validationElement) => {
        element.classList?.remove?.("input-validation-error");
        element.setAttribute?.("aria-invalid", "false");
        if (validationElement) {
            validationElement.textContent = "";
            validationElement.classList?.remove?.("field-validation-error");
            validationElement.classList?.add?.("field-validation-valid");
        }
    };

    const clearRenderedAoiValidation = () => {
        hasServerAoiError = false;
        aoiInput.dataset.serverInvalid = "false";
        setMissingControl(aoiInput, false);
        clearRenderedValidation(aoiInput, aoiValidation);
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
        if (rectangle() && !hasArea()) {
            status.textContent = anchored() ? "Choose the opposite corner." : "Click one corner, then the opposite corner.";
            requestReadiness.textContent = status.textContent;
            return;
        }
        if (!hasArea()) {
            const remaining = 3 - points.length;
            const unit = remaining === 1 ? "point" : "points";
            status.textContent = points.length === 0
                ? "Use the map to add at least three points, or open the alternative area input."
                : `Add ${remaining} more ${unit} to draw an area.`;
            requestReadiness.textContent = demoSelectionButton ? "Select an area, dates, and a collection to purchase data. You can also load a known fixture example to explore the complete purchase flow." : "Select an area, dates, and a collection to purchase data.";
            return;
        }

        if (hasServerAoiError) {
            const message = aoiValidation?.textContent?.trim() ||
                "Correct the selected area before continuing to purchase.";
            status.textContent = message;
            requestReadiness.textContent = message;
            return;
        }

        const requestIssues = requestDetailIssues();
        const requestIssueMessage = requestIssues.find(issue => issue.message)?.message;
        if (requestIssueMessage) {
            status.textContent = requestIssueMessage;
            requestReadiness.textContent = requestIssueMessage;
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
        if (rectangle()) {
            areaActions.style.left = "";
            areaActions.style.top = "";
            return;
        }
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

        updateTools();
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

        if (hasServerAoiError) {
            closeDraftConfirmation();
            clearMissingRequestDetails();
            setMissingControl(aoiInput, true);
            alternativeInput.open = true;
            const message = aoiValidation?.textContent?.trim() ||
                "Correct the selected area before continuing to purchase.";
            requestReadiness.textContent = message;
            status.textContent = message;
            aoiInput.focus?.();
            return;
        }

        const requestIssues = requestDetailIssues();
        if (requestIssues.length > 0) {
            closeDraftConfirmation();
            clearMissingRequestDetails();
            requestIssues.forEach(issue => setMissingControl(issue.input, true));
            const issueMessage = requestIssues.find(issue => issue.message)?.message;
            const missingLabels = requestIssues.map(issue => issue.label).join(", ");
            const message = issueMessage ?? `Before you can purchase data, add ${missingLabels}.`;
            requestReadiness.textContent = message;
            status.textContent = message;
            requestIssues[0].input.focus?.();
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
        clearRenderedAoiValidation();
        points = [];
        render();
    };

    const loadDemoSelection = () => {
        tool.value = "polygon";
        clearRenderedAoiValidation();
        clearRenderedValidation(startDateInput, startDateValidation);
        clearRenderedValidation(endDateInput, endDateValidation);
        clearRenderedValidation(collectionPicker, collectionsValidation);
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
        clearRenderedAoiValidation();
        if (!aoiInput.value.trim()) {
            clearArea();
            return;
        }

        tool.value = "polygon";
        if (!loadExistingPolygon()) {
            points = [];
            updateTools();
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
    if (demoSelectionButton) demoSelectionButton.hidden = false;
    alternativeConfirmDraftButton.type = "button";
    alternativeConfirmDraftButton.textContent = "Purchase data";
    const coordinate = ({ lat, lng }) => ({
        latitude: normaliseCoordinate(lat),
        longitude: normaliseCoordinate(lng)
    });

    const oppositeCorner = (anchor, target) => {
        if (!square.checked) return coordinate(target);

        const origin = map.project([anchor.latitude, anchor.longitude]);
        const end = map.project([target.lat, target.lng]);
        const dx = end.x - origin.x;
        const dy = end.y - origin.y;
        const side = Math.min(Math.abs(dx), Math.abs(dy));
        return coordinate(map.unproject([
            origin.x + Math.sign(dx) * side,
            origin.y + Math.sign(dy) * side
        ]));
    };

    const corners = target => {
        const first = points[0];
        const raw = coordinate(target);
        if (first.latitude === raw.latitude || first.longitude === raw.longitude) return [];
        const last = oppositeCorner(first, target);
        if (first.latitude === last.latitude || first.longitude === last.longitude) return [];
        return [
            first,
            { latitude: first.latitude, longitude: last.longitude },
            last,
            { latitude: last.latitude, longitude: first.longitude }
        ];
    };

    const clearPreview = () => {
        if (anchored() && polygonLayer) {
            map.removeLayer(polygonLayer);
            polygonLayer = null;
        }
    };

    tools.hidden = false;
    tool.addEventListener("change", () => {
        updateTools();
        updateRequestStatus();
    });
    cancel.addEventListener("click", clearArea);
    map.on("mousemove", event => {
        if (!anchored() || event.originalEvent?.buttons) return;
        clearPreview();
        const outline = corners(event.latlng);
        if (outline.length) {
            polygonLayer = window.L.polygon(
                outline.map(point => [point.latitude, point.longitude]),
                { interactive: false, dashArray: "6 4", color: "#1f5a94" }).addTo(map);
        }
    });
    map.on("click", event => {
        if (rectangle() && hasArea()) return;
        if (anchored()) {
            const outline = corners(event.latlng);
            if (!outline.length) {
                clearPreview();
                hint.textContent = "Choose another corner with both width and height.";
                return;
            }
            points = outline;
        } else {
            points.push(coordinate(event.latlng));
        }
        clearRenderedAoiValidation();
        render();
    });
    map.on("move zoom", () => {
        clearPreview();
        positionAreaActions();
    });
    clearAreaButton.addEventListener("click", clearArea);
    demoSelectionButton?.addEventListener("click", loadDemoSelection);
    mapReviewDraftButton.addEventListener("click", showDraftConfirmation);
    requestReviewDraftButton.addEventListener("click", showDraftConfirmation);
    alternativeConfirmDraftButton.addEventListener("click", () => {
        if (!rectangle()) synchroniseGeoJsonInput();
        showDraftConfirmation();
    });
    editDraftButton.addEventListener("click", () => {
        closeDraftConfirmation();
        updateRequestStatus();
    });
    [startDateInput, endDateInput].forEach(input => {
        input.addEventListener("change", () => {
            closeDraftConfirmation();
            clearMissingRequestDetails();
            clearRenderedValidation(startDateInput, startDateValidation);
            clearRenderedValidation(endDateInput, endDateValidation);
            updateReviewAvailability();
            updateRequestStatus();
        });
    });
    collectionInputs.forEach(input => {
        input.addEventListener("change", () => {
            closeDraftConfirmation();
            clearMissingRequestDetails();
            clearRenderedValidation(collectionPicker, collectionsValidation);
            updateReviewAvailability();
            updateRequestStatus();
        });
    });
    aoiInput.addEventListener("change", synchroniseGeoJsonInput);
    aoiInput.addEventListener("input", () => {
        clearRenderedAoiValidation();
        closeDraftConfirmation();
    });
    form.addEventListener("submit", event => {
        if (!confirmationCard.hidden && !confirmDraftButton.disabled && isReadyForReview()) {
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
