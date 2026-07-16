const maplibreScriptUrl = '/vendor/maplibre/maplibre-gl.js';
const maplibreCssUrl = '/vendor/maplibre/maplibre-gl.css';
const defaultCenter = [51.389, 35.6892];

const maps = new WeakMap();
let maplibreLoadPromise;

export async function initialize(element) {
    if (!element) {
        throw new Error('Live map element was not available.');
    }

    await ensureMapLibre();

    const map = new maplibregl.Map({
        container: element,
        style: createRasterStyle(),
        center: defaultCenter,
        zoom: 10,
        attributionControl: true
    });

    map.addControl(new maplibregl.NavigationControl({ visualizePitch: false }), 'top-right');

    map.on('error', event => {
        console.warn('Live map asset or tile error.', event?.error ?? event);
    });

    await new Promise(resolve => {
        map.once('load', resolve);
    });

    addSourcesAndLayers(map);
    maps.set(element, { map, hasMovedCamera: false });
}

export function update(element, state) {
    const entry = maps.get(element);
    if (!entry) {
        return;
    }

    const geofenceFeatures = toGeofenceFeatures(state?.geofences ?? []);
    setSourceData(entry.map, 'live-geofences', {
        type: 'FeatureCollection',
        features: geofenceFeatures
    });

    const vehicleFeatures = toVehicleFeatures(state?.vehicles ?? [], state?.selectedVehicleId);
    setSourceData(entry.map, 'live-vehicles', {
        type: 'FeatureCollection',
        features: vehicleFeatures
    });

    const trailFeatures = toTrailFeatures(state?.trail ?? []);
    setSourceData(entry.map, 'live-trail', {
        type: 'FeatureCollection',
        features: trailFeatures
    });

    fitCamera(entry, vehicleFeatures, state?.selectedVehicle, trailFeatures);
}

export function dispose(element) {
    const entry = maps.get(element);
    if (!entry) {
        return;
    }

    entry.map.remove();
    maps.delete(element);
}

async function ensureMapLibre() {
    if (window.maplibregl) {
        ensureMapLibreCss();
        return;
    }

    if (!maplibreLoadPromise) {
        ensureMapLibreCss();
        maplibreLoadPromise = new Promise((resolve, reject) => {
            const script = document.createElement('script');
            script.src = maplibreScriptUrl;
            script.async = true;
            script.onload = () => resolve();
            script.onerror = () => reject(new Error('Local MapLibre script could not be loaded.'));
            document.head.appendChild(script);
        });
    }

    await maplibreLoadPromise;

    if (!window.maplibregl) {
        throw new Error('MapLibre loaded without exposing the map library.');
    }
}

function ensureMapLibreCss() {
    if (document.querySelector(`link[href="${maplibreCssUrl}"]`)) {
        return;
    }

    const link = document.createElement('link');
    link.rel = 'stylesheet';
    link.href = maplibreCssUrl;
    document.head.appendChild(link);
}

function createRasterStyle() {
    return {
        version: 8,
        sources: {
            osm: {
                type: 'raster',
                tiles: ['https://tile.openstreetmap.org/{z}/{x}/{y}.png'],
                tileSize: 256,
                attribution: '&copy; OpenStreetMap contributors'
            }
        },
        layers: [
            {
                id: 'base-background',
                type: 'background',
                paint: {
                    'background-color': '#e6ece8'
                }
            },
            {
                id: 'osm',
                type: 'raster',
                source: 'osm'
            }
        ]
    };
}

function addSourcesAndLayers(map) {
    map.addSource('live-geofences', emptyFeatureCollectionSource());
    map.addSource('live-trail', emptyFeatureCollectionSource());
    map.addSource('live-vehicles', emptyFeatureCollectionSource());

    map.addLayer({
        id: 'live-geofence-fills',
        type: 'fill',
        source: 'live-geofences',
        filter: ['==', ['get', 'featureType'], 'area'],
        paint: {
            'fill-color': '#2b6cb0',
            'fill-opacity': 0.12
        }
    });

    map.addLayer({
        id: 'live-geofence-outlines',
        type: 'line',
        source: 'live-geofences',
        filter: ['==', ['get', 'featureType'], 'area'],
        paint: {
            'line-color': '#2b6cb0',
            'line-width': 2,
            'line-opacity': 0.72,
            'line-dasharray': [2, 1.5]
        }
    });

    map.addLayer({
        id: 'live-geofence-labels',
        type: 'symbol',
        source: 'live-geofences',
        filter: ['==', ['get', 'featureType'], 'label'],
        layout: {
            'text-field': ['get', 'name'],
            'text-size': 12,
            'text-anchor': 'center',
            'text-allow-overlap': false
        },
        paint: {
            'text-color': '#1a365d',
            'text-halo-color': '#ffffff',
            'text-halo-width': 1.5
        }
    });

    map.addLayer({
        id: 'live-trail-line',
        type: 'line',
        source: 'live-trail',
        filter: ['==', ['geometry-type'], 'LineString'],
        paint: {
            'line-color': '#176b87',
            'line-width': 4,
            'line-opacity': 0.82
        }
    });

    map.addLayer({
        id: 'live-trail-points',
        type: 'circle',
        source: 'live-trail',
        filter: ['==', ['geometry-type'], 'Point'],
        paint: {
            'circle-radius': 4,
            'circle-color': '#ffffff',
            'circle-stroke-color': '#176b87',
            'circle-stroke-width': 2
        }
    });

    map.addLayer({
        id: 'live-vehicle-markers',
        type: 'circle',
        source: 'live-vehicles',
        paint: {
            'circle-radius': ['case', ['get', 'selected'], 10, 7],
            'circle-color': [
                'match',
                ['get', 'status'],
                'Moving', '#2f855a',
                'Idle', '#b7791f',
                'Stopped', '#4a5568',
                'Offline', '#c53030',
                '#6b46c1'
            ],
            'circle-stroke-color': '#ffffff',
            'circle-stroke-width': ['case', ['get', 'selected'], 3, 2]
        }
    });

    map.addLayer({
        id: 'live-vehicle-labels',
        type: 'symbol',
        source: 'live-vehicles',
        layout: {
            'text-field': ['get', 'plateNumber'],
            'text-size': 12,
            'text-offset': [0, 1.3],
            'text-anchor': 'top'
        },
        paint: {
            'text-color': '#172026',
            'text-halo-color': '#ffffff',
            'text-halo-width': 1.5
        }
    });

    map.on('click', 'live-vehicle-markers', event => {
        const feature = event.features?.[0];
        if (!feature) {
            return;
        }

        const coordinates = feature.geometry.coordinates.slice();
        const description = [
            `<strong>${escapeHtml(feature.properties.plateNumber)}</strong>`,
            `<span>${escapeHtml(feature.properties.status)}</span>`,
            `<span>${escapeHtml(feature.properties.driverDevice)}</span>`,
            `<span>${escapeHtml(feature.properties.lastUpdate)}</span>`
        ].join('<br />');

        new maplibregl.Popup()
            .setLngLat(coordinates)
            .setHTML(description)
            .addTo(map);
    });

    map.on('click', 'live-geofence-fills', event => {
        showGeofencePopup(map, event);
    });

    map.on('click', 'live-geofence-labels', event => {
        showGeofencePopup(map, event);
    });

    map.on('mouseenter', 'live-vehicle-markers', () => {
        map.getCanvas().style.cursor = 'pointer';
    });

    map.on('mouseleave', 'live-vehicle-markers', () => {
        map.getCanvas().style.cursor = '';
    });

    for (const layerId of ['live-geofence-fills', 'live-geofence-labels']) {
        map.on('mouseenter', layerId, () => {
            map.getCanvas().style.cursor = 'pointer';
        });

        map.on('mouseleave', layerId, () => {
            map.getCanvas().style.cursor = '';
        });
    }
}

function emptyFeatureCollectionSource() {
    return {
        type: 'geojson',
        data: {
            type: 'FeatureCollection',
            features: []
        }
    };
}

function setSourceData(map, sourceName, data) {
    const source = map.getSource(sourceName);
    if (source) {
        source.setData(data);
    }
}

function toVehicleFeatures(vehicles, selectedVehicleId) {
    return vehicles
        .filter(vehicle => isCoordinate(vehicle.longitude, vehicle.latitude))
        .map(vehicle => ({
            type: 'Feature',
            geometry: {
                type: 'Point',
                coordinates: [vehicle.longitude, vehicle.latitude]
            },
            properties: {
                vehicleId: vehicle.vehicleId,
                plateNumber: vehicle.plateNumber,
                status: vehicle.status,
                speedKph: vehicle.speedKph,
                lastUpdate: vehicle.lastUpdate,
                driverDevice: vehicle.driverDevice,
                selected: selectedVehicleId === vehicle.vehicleId
            }
        }));
}

function toTrailFeatures(points) {
    const validPoints = points.filter(point => isCoordinate(point.longitude, point.latitude));
    const features = validPoints.map(point => ({
        type: 'Feature',
        geometry: {
            type: 'Point',
            coordinates: [point.longitude, point.latitude]
        },
        properties: {
            telemetryRecordId: point.telemetryRecordId,
            timestamp: point.timestamp
        }
    }));

    if (validPoints.length > 1) {
        features.unshift({
            type: 'Feature',
            geometry: {
                type: 'LineString',
                coordinates: validPoints.map(point => [point.longitude, point.latitude])
            },
            properties: {}
        });
    }

    return features;
}

function toGeofenceFeatures(geofences) {
    const features = [];

    for (const geofence of geofences) {
        if (geofence.shapeType === 'Polygon') {
            features.push(...toPolygonGeofenceFeatures(geofence));
            continue;
        }

        if (!isCoordinate(geofence.centerLongitude, geofence.centerLatitude)
            || !Number.isFinite(geofence.radiusMeters)
            || geofence.radiusMeters <= 0) {
            continue;
        }

        const properties = {
            featureType: 'area',
            geofenceId: geofence.geofenceId,
            name: geofence.name,
            category: geofence.category,
            shapeType: 'Circle',
            radiusMeters: geofence.radiusMeters,
            vehicleGroupCount: geofence.vehicleGroupCount
        };

        features.push({
            type: 'Feature',
            geometry: {
                type: 'Polygon',
                coordinates: [toCircleCoordinates(
                    geofence.centerLongitude,
                    geofence.centerLatitude,
                    geofence.radiusMeters)]
            },
            properties
        });

        features.push({
            type: 'Feature',
            geometry: {
                type: 'Point',
                coordinates: [geofence.centerLongitude, geofence.centerLatitude]
            },
            properties: {
                ...properties,
                featureType: 'label'
            }
        });
    }

    return features;
}

function toPolygonGeofenceFeatures(geofence) {
    const coordinates = toValidPolygonCoordinates(geofence.polygonVertices ?? []);
    if (coordinates.length < 3) {
        return [];
    }

    const properties = {
        featureType: 'area',
        geofenceId: geofence.geofenceId,
        name: geofence.name,
        category: geofence.category,
        shapeType: 'Polygon',
        radiusMeters: null,
        vehicleGroupCount: geofence.vehicleGroupCount
    };

    return [
        {
            type: 'Feature',
            geometry: {
                type: 'Polygon',
                coordinates: [closeRing(coordinates)]
            },
            properties
        },
        {
            type: 'Feature',
            geometry: {
                type: 'Point',
                coordinates: polygonLabelCoordinate(coordinates)
            },
            properties: {
                ...properties,
                featureType: 'label'
            }
        }
    ];
}

function toCircleCoordinates(centerLongitude, centerLatitude, radiusMeters) {
    const earthRadiusMeters = 6378137;
    const angularDistance = radiusMeters / earthRadiusMeters;
    const centerLatRad = toRadians(centerLatitude);
    const centerLonRad = toRadians(centerLongitude);
    const coordinates = [];
    const steps = 96;

    for (let index = 0; index <= steps; index += 1) {
        const bearing = 2 * Math.PI * index / steps;
        const latRad = Math.asin(
            Math.sin(centerLatRad) * Math.cos(angularDistance)
            + Math.cos(centerLatRad) * Math.sin(angularDistance) * Math.cos(bearing));
        const lonRad = centerLonRad + Math.atan2(
            Math.sin(bearing) * Math.sin(angularDistance) * Math.cos(centerLatRad),
            Math.cos(angularDistance) - Math.sin(centerLatRad) * Math.sin(latRad));

        coordinates.push([normalizeLongitude(toDegrees(lonRad)), toDegrees(latRad)]);
    }

    return coordinates;
}

function showGeofencePopup(map, event) {
    const feature = event.features?.[0];
    if (!feature) {
        return;
    }

    const coordinates = event.lngLat;
    const description = [
        `<strong>${escapeHtml(feature.properties.name)}</strong>`,
        `<span>${escapeHtml(feature.properties.category)}</span>`,
        `<span>${escapeHtml(formatShape(feature.properties.shapeType, feature.properties.radiusMeters))}</span>`,
        `<span>${escapeHtml(formatGroupCount(feature.properties.vehicleGroupCount))}</span>`
    ].join('<br />');

    new maplibregl.Popup()
        .setLngLat(coordinates)
        .setHTML(description)
        .addTo(map);
}

function fitCamera(entry, vehicleFeatures, selectedVehicle, trailFeatures) {
    const bounds = new maplibregl.LngLatBounds();
    let hasBounds = false;

    if (selectedVehicle && isCoordinate(selectedVehicle.longitude, selectedVehicle.latitude)) {
        bounds.extend([selectedVehicle.longitude, selectedVehicle.latitude]);
        hasBounds = true;
    }

    for (const feature of trailFeatures) {
        if (feature.geometry.type === 'Point') {
            bounds.extend(feature.geometry.coordinates);
            hasBounds = true;
        }
    }

    if (!hasBounds) {
        for (const feature of vehicleFeatures) {
            bounds.extend(feature.geometry.coordinates);
            hasBounds = true;
        }
    }

    if (!hasBounds) {
        return;
    }

    const northEast = bounds.getNorthEast();
    const southWest = bounds.getSouthWest();
    if (northEast.lng === southWest.lng && northEast.lat === southWest.lat) {
        entry.map.easeTo({
            center: bounds.getCenter(),
            zoom: entry.hasMovedCamera ? Math.max(entry.map.getZoom(), 12) : 12,
            duration: entry.hasMovedCamera ? 450 : 0
        });
    } else {
        entry.map.fitBounds(bounds, {
            padding: 64,
            maxZoom: 14,
            duration: entry.hasMovedCamera ? 450 : 0
        });
    }

    entry.hasMovedCamera = true;
}

function isCoordinate(longitude, latitude) {
    return Number.isFinite(longitude)
        && Number.isFinite(latitude)
        && longitude >= -180
        && longitude <= 180
        && latitude >= -90
        && latitude <= 90;
}

function toRadians(degrees) {
    return degrees * Math.PI / 180;
}

function toDegrees(radians) {
    return radians * 180 / Math.PI;
}

function normalizeLongitude(longitude) {
    return ((longitude + 540) % 360) - 180;
}

function formatRadius(radiusMeters) {
    const radius = Number(radiusMeters);
    if (!Number.isFinite(radius)) {
        return 'Radius unavailable';
    }

    return radius >= 1000
        ? `${(radius / 1000).toFixed(1)} km radius`
        : `${radius.toFixed(0)} m radius`;
}

function formatShape(shapeType, radiusMeters) {
    return shapeType === 'Polygon' ? 'Polygon' : formatRadius(radiusMeters);
}

function toValidPolygonCoordinates(vertices) {
    return vertices
        .slice()
        .sort((left, right) => (left.sequence ?? 0) - (right.sequence ?? 0))
        .map(vertex => [vertex.longitude, vertex.latitude])
        .filter(coordinate => isCoordinate(coordinate[0], coordinate[1]));
}

function closeRing(coordinates) {
    const ring = coordinates.slice();
    const first = ring[0];
    const last = ring[ring.length - 1];
    if (first && last && (first[0] !== last[0] || first[1] !== last[1])) {
        ring.push(first);
    }

    return ring;
}

function polygonLabelCoordinate(coordinates) {
    const sum = coordinates.reduce(
        (accumulator, coordinate) => [accumulator[0] + coordinate[0], accumulator[1] + coordinate[1]],
        [0, 0]);

    return [sum[0] / coordinates.length, sum[1] / coordinates.length];
}

function formatGroupCount(vehicleGroupCount) {
    const count = Number(vehicleGroupCount);
    if (!Number.isFinite(count) || count <= 0) {
        return 'No assigned groups';
    }

    return count === 1 ? '1 assigned group' : `${count} assigned groups`;
}

function escapeHtml(value) {
    return String(value ?? '')
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;')
        .replaceAll("'", '&#039;');
}
