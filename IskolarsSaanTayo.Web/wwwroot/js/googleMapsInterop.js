// Google Maps JS API interop for <GoogleMapCanvas />.
//
// ES module contract consumed by IskolarsSaanTayo.Web/Components/Map/GoogleMapCanvas.razor.
// Uses the maps/js v3 "weekly" channel with the `maps` and `marker` libraries and
// renders pins with AdvancedMarkerElement (no legacy Marker icons).

const SCRIPT_URL_PREFIX = "https://maps.googleapis.com/maps/api/js";
const CATEGORY_COLORS = Object.freeze({
    "Food Trip": "#8B0000", // PUP Maroon
    "Study Nook": "#1E88E5", // Amenity Blue
    "Chill & Fun": "#2E7D32" // Success Green
});
const FALLBACK_PIN_COLOR = "#555555";
const CAMPUS_ANCHOR_COLOR = "#8B0000";
const CAMPUS_BADGE_COLOR = "#FFD700"; // PUP Gold
const SELECTED_RING_COLOR = "#FFD700"; // PUP Gold
const BASE_PIN_Z_INDEX = 10;
const SELECTED_PIN_Z_INDEX = 20;
const CAMPUS_ANCHOR_Z_INDEX = 30;
const IMPORT_LIBRARY_TIMEOUT_MS = 10000;
const IMPORT_LIBRARY_POLL_MS = 25;

/** elementId -> { map, dotNetRef, anchorMarker, markers, listeners } */
const instances = new Map();

/** elementId -> { map, circle, anchorMarker, pickerMarker, dotNetRef, listeners } */
const pickerInstances = new Map();

/** Singleton so navigating away and back never double-loads the Google script. */
let loaderPromise = null;

/**
 * The `loading=async` bootstrap script fires `onload` before it has defined
 * `google.maps.importLibrary`, so the script load alone is not a readiness signal.
 */
function waitForImportLibrary(timeoutMs) {
    if (typeof window.google?.maps?.importLibrary === "function") {
        return Promise.resolve();
    }

    return new Promise((resolve, reject) => {
        const startedAt = performance.now();
        const timer = setInterval(() => {
            if (typeof window.google?.maps?.importLibrary === "function") {
                clearInterval(timer);
                resolve();
                return;
            }

            if (performance.now() - startedAt > timeoutMs) {
                clearInterval(timer);
                reject(new Error("The Google Maps API did not finish initializing."));
            }
        }, IMPORT_LIBRARY_POLL_MS);
    });
}

function loadGoogleMaps(apiKey) {
    if (loaderPromise) {
        return loaderPromise;
    }

    if (typeof window.google?.maps?.importLibrary === "function") {
        loaderPromise = Promise.resolve();
        return loaderPromise;
    }

    loaderPromise = new Promise((resolve, reject) => {
        const script = document.createElement("script");
        script.src = `${SCRIPT_URL_PREFIX}?key=${encodeURIComponent(apiKey)}&v=weekly&loading=async`;
        script.async = true;

        const fail = (error) => {
            script.remove();
            loaderPromise = null;
            reject(error);
        };

        script.onerror = () => fail(new Error("The Google Maps script failed to load."));
        script.onload = () => {
            waitForImportLibrary(IMPORT_LIBRARY_TIMEOUT_MS).then(resolve, fail);
        };
        document.head.appendChild(script);
    });

    return loaderPromise;
}

function hasValidCoordinates(place) {
    return Number.isFinite(place?.latitude) && Number.isFinite(place?.longitude);
}

function applyStyles(element, styles) {
    Object.assign(element.style, styles);
}

function createCampusBadge() {
    const badge = document.createElement("div");
    badge.textContent = "PUP";
    badge.setAttribute("role", "img");
    badge.setAttribute("aria-label", "PUP Main Campus");
    applyStyles(badge, {
        display: "inline-flex",
        alignItems: "center",
        justifyContent: "center",
        padding: "3px 8px",
        borderRadius: "9999px",
        border: `2px solid ${CAMPUS_ANCHOR_COLOR}`,
        backgroundColor: CAMPUS_BADGE_COLOR,
        color: CAMPUS_ANCHOR_COLOR,
        fontFamily: "system-ui, -apple-system, 'Segoe UI', sans-serif",
        fontSize: "12px",
        fontWeight: "800",
        letterSpacing: "0.5px",
        lineHeight: "1.2",
        boxShadow: "0 2px 6px rgba(0, 0, 0, 0.25)",
        whiteSpace: "nowrap"
    });
    return badge;
}

function createPlacePin(place, isSelected) {
    const color = CATEGORY_COLORS[place.category] ?? FALLBACK_PIN_COLOR;
    // Decorative only: the AdvancedMarkerElement host owns focus, the accessible
    // name (via `title`), and keyboard activation for `gmpClickable` markers.
    const pin = document.createElement("div");
    pin.setAttribute("aria-hidden", "true");
    applyStyles(pin, {
        display: "flex",
        alignItems: "center",
        justifyContent: "center",
        width: "26px",
        height: "26px",
        borderRadius: "9999px",
        border: "2px solid #FFFFFF",
        backgroundColor: color,
        boxShadow: isSelected
            ? `0 0 0 4px ${SELECTED_RING_COLOR}, 0 3px 8px rgba(0, 0, 0, 0.35)`
            : "0 2px 6px rgba(0, 0, 0, 0.3)",
        transform: isSelected ? "scale(1.2)" : "scale(1)",
        transition: "transform 150ms ease-out, box-shadow 150ms ease-out",
        cursor: "pointer"
    });

    const dot = document.createElement("span");
    applyStyles(dot, {
        width: "8px",
        height: "8px",
        borderRadius: "9999px",
        backgroundColor: "#FFFFFF"
    });
    pin.appendChild(dot);

    return pin;
}

function createClickHandler(instance, marker, placeId) {
    return () => {
        instance.map.panTo(marker.position);
        void instance.dotNetRef.invokeMethodAsync("OnMarkerSelected", placeId);
    };
}

/**
 * Initializes a map on the element and renders the PUP Main Campus anchor badge.
 * Rejects when the Google Maps script or its libraries cannot be loaded.
 */
export async function initMap(elementId, apiKey, mapId, centerLat, centerLng, zoom, dotNetRef) {
    const element = document.getElementById(elementId);
    if (!element) {
        throw new Error(`Map container "${elementId}" was not found.`);
    }

    await loadGoogleMaps(apiKey);

    const [maps, marker] = await Promise.all([
        google.maps.importLibrary("maps"),
        google.maps.importLibrary("marker")
    ]);

    if (instances.has(elementId)) {
        disposeMap(elementId);
    }

    const center = { lat: Number(centerLat), lng: Number(centerLng) };
    const map = new maps.Map(element, {
        mapId,
        center,
        zoom: Number(zoom),
        mapTypeControl: false,
        streetViewControl: false,
        fullscreenControl: false
    });

    const anchorMarker = new marker.AdvancedMarkerElement({
        map,
        position: center,
        title: "PUP Main Campus",
        zIndex: CAMPUS_ANCHOR_Z_INDEX,
        content: createCampusBadge()
    });

    instances.set(elementId, {
        map,
        markerLibrary: marker,
        dotNetRef,
        anchorMarker,
        markers: new Map(),
        listeners: []
    });
}

/**
 * Syncs place markers for a map instance. Existing markers are kept and only
 * their selected styling changes, so selection never rebuilds every pin.
 * Returns the number of rendered markers.
 */
export function setMarkers(elementId, places, selectedPlaceId) {
    const instance = instances.get(elementId);
    if (!instance) {
        return 0;
    }

    const nextIds = new Set();
    let rendered = 0;

    for (const place of Array.isArray(places) ? places : []) {
        const placeId = String(place?.placeId ?? "");
        if (!placeId || !hasValidCoordinates(place)) {
            continue;
        }

        const isSelected = placeId === String(selectedPlaceId ?? "");
        const position = { lat: Number(place.latitude), lng: Number(place.longitude) };
        nextIds.add(placeId);

        let marker = instance.markers.get(placeId);
        if (!marker) {
            marker = new instance.markerLibrary.AdvancedMarkerElement({
                map: instance.map,
                position,
                title: place.name ?? placeId,
                gmpClickable: true,
                zIndex: isSelected ? SELECTED_PIN_Z_INDEX : BASE_PIN_Z_INDEX,
                content: createPlacePin(place, isSelected)
            });
            // "gmp-click" is the AdvancedMarkerElement event; it also covers keyboard
            // activation, which the legacy addListener("click") path warns about.
            const clickHandler = createClickHandler(instance, marker, placeId);
            marker.addEventListener("gmp-click", clickHandler);
            instance.listeners.push(() => marker.removeEventListener("gmp-click", clickHandler));
            instance.markers.set(placeId, marker);
        } else {
            marker.position = position;
            if (marker.__iskolarsSelected !== isSelected) {
                marker.content = createPlacePin(place, isSelected);
                marker.zIndex = isSelected ? SELECTED_PIN_Z_INDEX : BASE_PIN_Z_INDEX;
            }
        }

        marker.__iskolarsSelected = isSelected;
        rendered++;
    }

    for (const [placeId, marker] of instance.markers) {
        if (!nextIds.has(placeId)) {
            removeMarker(instance, placeId, marker);
        }
    }

    return rendered;
}

/** Smoothly pans and zooms to a place. */
export function focusPlace(elementId, lat, lng, zoom = 17) {
    const instance = instances.get(elementId);
    if (!instance) {
        return;
    }

    instance.map.panTo({ lat: Number(lat), lng: Number(lng) });
    instance.map.setZoom(Number(zoom));
}

/** Fits the viewport to every rendered place marker, or to the campus when none exist. */
export function fitCampusBounds(elementId, lat, lng, zoom) {
    const instance = instances.get(elementId);
    if (!instance) {
        return;
    }

    const bounds = new google.maps.LatLngBounds();
    let hasMarkers = false;
    for (const marker of instance.markers.values()) {
        bounds.extend(marker.position);
        hasMarkers = true;
    }

    if (!hasMarkers) {
        recenterCampus(elementId, lat, lng, zoom);
        return;
    }

    bounds.extend(instance.anchorMarker.position);
    instance.map.fitBounds(bounds, { top: 64, right: 64, bottom: 64, left: 64 });
}

/** Pans back to PUP Main Campus and restores the default zoom. */
export function recenterCampus(elementId, lat, lng, zoom) {
    const instance = instances.get(elementId);
    if (!instance) {
        return;
    }

    instance.map.panTo({ lat: Number(lat), lng: Number(lng) });
    instance.map.setZoom(Number(zoom));
}

function removeMarker(instance, placeId, marker) {
    if (window.google?.maps?.event) {
        google.maps.event.clearInstanceListeners(marker);
    }
    marker.map = null;
    instance.markers.delete(placeId);
}

/** Removes listeners and marker references, then deletes the instance entry. */
export function disposeMap(elementId) {
    const instance = instances.get(elementId);
    if (!instance) {
        return;
    }

    for (const cleanup of instance.listeners) {
        try {
            cleanup();
        } catch {
            // The marker content may already be detached; nothing left to clean.
        }
    }

    for (const [placeId, marker] of instance.markers) {
        removeMarker(instance, placeId, marker);
    }

    if (window.google?.maps?.event) {
        google.maps.event.clearInstanceListeners(instance.map);
    }

    instance.anchorMarker.map = null;
    instance.markers.clear();
    instance.listeners.length = 0;
    instances.delete(elementId);
}

/**
 * Moves keyboard focus to a container. Used after a selection replaces the
 * focused list so the workspace keeps receiving key handlers such as Escape.
 */
export function focusElement(element) {
    if (element instanceof HTMLElement) {
        element.focus({ preventScroll: true });
    }
}

function createPickerPin() {
    const pin = document.createElement("div");
    pin.setAttribute("aria-hidden", "true");
    applyStyles(pin, {
        display: "flex",
        alignItems: "center",
        justifyContent: "center",
        width: "30px",
        height: "30px",
        borderRadius: "9999px",
        border: "3px solid #FFFFFF",
        backgroundColor: CAMPUS_ANCHOR_COLOR,
        boxShadow: `0 0 0 3px ${CAMPUS_BADGE_COLOR}, 0 4px 10px rgba(0, 0, 0, 0.35)`,
        cursor: "grab"
    });

    const dot = document.createElement("span");
    applyStyles(dot, {
        width: "10px",
        height: "10px",
        borderRadius: "9999px",
        backgroundColor: CAMPUS_BADGE_COLOR
    });
    pin.appendChild(dot);

    return pin;
}

function extractLatLng(position) {
    if (!position) {
        return null;
    }

    const lat = typeof position.lat === "function" ? position.lat() : Number(position.lat);
    const lng = typeof position.lng === "function" ? position.lng() : Number(position.lng);
    if (!Number.isFinite(lat) || !Number.isFinite(lng)) {
        return null;
    }

    return { lat, lng };
}

/**
 * Initializes an interactive 1 km location picker map on the element with a
 * non-clickable radius circle around PUP Main Campus and a draggable marker.
 */
export async function initLocationPicker(
    elementId,
    apiKey,
    mapId,
    campusLat,
    campusLng,
    initialLat,
    initialLng,
    radiusMeters,
    zoom,
    dotNetRef
) {
    const element = document.getElementById(elementId);
    if (!element) {
        throw new Error(`Location picker container "${elementId}" was not found.`);
    }

    await loadGoogleMaps(apiKey);

    const [maps, marker] = await Promise.all([
        google.maps.importLibrary("maps"),
        google.maps.importLibrary("marker")
    ]);

    if (pickerInstances.has(elementId)) {
        disposeLocationPicker(elementId);
    }

    const campusCenter = { lat: Number(campusLat), lng: Number(campusLng) };
    const initialCenter = { lat: Number(initialLat), lng: Number(initialLng) };

    const map = new maps.Map(element, {
        mapId,
        center: initialCenter,
        zoom: Number(zoom),
        mapTypeControl: false,
        streetViewControl: false,
        fullscreenControl: false
    });

    const circle = new google.maps.Circle({
        map,
        center: campusCenter,
        radius: Number(radiusMeters),
        strokeColor: "#8B0000",
        strokeOpacity: 0.75,
        strokeWeight: 2,
        fillColor: "#8B0000",
        fillOpacity: 0.08,
        clickable: false
    });

    const anchorMarker = new marker.AdvancedMarkerElement({
        map,
        position: campusCenter,
        title: "PUP Main Campus",
        zIndex: CAMPUS_ANCHOR_Z_INDEX,
        content: createCampusBadge()
    });

    const pickerMarker = new marker.AdvancedMarkerElement({
        map,
        position: initialCenter,
        title: "Selected Place Location",
        gmpDraggable: true,
        zIndex: SELECTED_PIN_Z_INDEX,
        content: createPickerPin()
    });

    const listeners = [];

    const mapClickListener = map.addListener("click", (event) => {
        const coords = extractLatLng(event?.latLng);
        if (!coords) {
            return;
        }

        pickerMarker.position = coords;
        void dotNetRef.invokeMethodAsync("OnLocationPicked", coords.lat, coords.lng);
    });
    listeners.push(mapClickListener);

    const dragEndListener = pickerMarker.addListener("dragend", () => {
        const coords = extractLatLng(pickerMarker.position);
        if (!coords) {
            return;
        }

        void dotNetRef.invokeMethodAsync("OnLocationPicked", coords.lat, coords.lng);
    });
    listeners.push(dragEndListener);

    pickerInstances.set(elementId, {
        map,
        circle,
        anchorMarker,
        pickerMarker,
        dotNetRef,
        listeners
    });
}

/** Moves the location picker marker and optionally pans the map. */
export function setPickerPosition(elementId, lat, lng, panTo = true) {
    const instance = pickerInstances.get(elementId);
    if (!instance) {
        return;
    }

    const nextLat = Number(lat);
    const nextLng = Number(lng);
    if (!Number.isFinite(nextLat) || !Number.isFinite(nextLng)) {
        return;
    }

    const nextPosition = { lat: nextLat, lng: nextLng };
    instance.pickerMarker.position = nextPosition;
    if (panTo) {
        instance.map.panTo(nextPosition);
    }
}

/** Removes listeners and marker/circle references for a location picker map. */
export function disposeLocationPicker(elementId) {
    const instance = pickerInstances.get(elementId);
    if (!instance) {
        return;
    }

    for (const listener of instance.listeners) {
        try {
            listener?.remove?.();
        } catch {
            // Listener may already be detached.
        }
    }

    if (window.google?.maps?.event) {
        google.maps.event.clearInstanceListeners(instance.pickerMarker);
        google.maps.event.clearInstanceListeners(instance.map);
    }

    instance.circle.setMap(null);
    instance.anchorMarker.map = null;
    instance.pickerMarker.map = null;
    instance.listeners.length = 0;
    pickerInstances.delete(elementId);
}
