const maplibreScriptUrl = '/vendor/maplibre/maplibre-gl.js';
const maplibreCssUrl = '/vendor/maplibre/maplibre-gl.css';
const defaultCenter = [51.389, 35.6892];

const maps = new WeakMap();
let maplibreLoadPromise;

export async function initialize(element) {
    if (!element) {
        throw new Error('Trip route map element was not available.');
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
        console.warn('Trip route map asset or tile error.', event?.error ?? event);
    });

    await new Promise(resolve => {
        map.once('load', resolve);
    });

    addSourcesAndLayers(map);
    maps.set(element, { map, routeKey: null });
}

export function update(element, state) {
    const entry = maps.get(element);
    if (!entry) {
        return;
    }

    const features = toRouteFeatures(state?.points ?? []);
    setSourceData(entry.map, 'trip-route', {
        type: 'FeatureCollection',
        features
    });

    const routeKey = `${state?.tripId ?? ''}:${features.length}`;
    fitCamera(entry, features, routeKey);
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
    map.addSource('trip-route', emptyFeatureCollectionSource());

    map.addLayer({
        id: 'trip-route-line',
        type: 'line',
        source: 'trip-route',
        filter: ['==', ['geometry-type'], 'LineString'],
        layout: {
            'line-cap': 'round',
            'line-join': 'round'
        },
        paint: {
            'line-color': '#176b87',
            'line-width': 5,
            'line-opacity': 0.86
        }
    });

    map.addLayer({
        id: 'trip-route-points',
        type: 'circle',
        source: 'trip-route',
        filter: ['all', ['==', ['geometry-type'], 'Point'], ['==', ['get', 'kind'], 'route']],
        paint: {
            'circle-radius': 4,
            'circle-color': '#ffffff',
            'circle-stroke-color': '#176b87',
            'circle-stroke-width': 2
        }
    });

    map.addLayer({
        id: 'trip-route-endpoints',
        type: 'circle',
        source: 'trip-route',
        filter: ['all', ['==', ['geometry-type'], 'Point'], ['!=', ['get', 'kind'], 'route']],
        paint: {
            'circle-radius': 8,
            'circle-color': [
                'match',
                ['get', 'kind'],
                'start', '#2f855a',
                'end', '#c53030',
                '#176b87'
            ],
            'circle-stroke-color': '#ffffff',
            'circle-stroke-width': 3
        }
    });

    map.addLayer({
        id: 'trip-route-endpoint-labels',
        type: 'symbol',
        source: 'trip-route',
        filter: ['all', ['==', ['geometry-type'], 'Point'], ['!=', ['get', 'kind'], 'route']],
        layout: {
            'text-field': ['get', 'label'],
            'text-size': 12,
            'text-offset': [0, 1.25],
            'text-anchor': 'top'
        },
        paint: {
            'text-color': '#172026',
            'text-halo-color': '#ffffff',
            'text-halo-width': 1.5
        }
    });

    map.on('click', 'trip-route-endpoints', event => {
        const feature = event.features?.[0];
        if (!feature) {
            return;
        }

        new maplibregl.Popup()
            .setLngLat(feature.geometry.coordinates.slice())
            .setHTML(endpointPopup(feature.properties))
            .addTo(map);
    });

    map.on('mouseenter', 'trip-route-endpoints', () => {
        map.getCanvas().style.cursor = 'pointer';
    });

    map.on('mouseleave', 'trip-route-endpoints', () => {
        map.getCanvas().style.cursor = '';
    });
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

function toRouteFeatures(points) {
    const validPoints = points
        .filter(point => isCoordinate(point.longitude, point.latitude))
        .sort((left, right) => left.sequence - right.sequence);

    const features = validPoints.map(point => pointFeature(point, 'route', `#${point.sequence}`));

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

    if (validPoints.length > 0) {
        features.push(pointFeature(validPoints[0], 'start', 'Start'));
        if (validPoints.length > 1) {
            features.push(pointFeature(validPoints[validPoints.length - 1], 'end', 'End'));
        }
    }

    return features;
}

function pointFeature(point, kind, label) {
    return {
        type: 'Feature',
        geometry: {
            type: 'Point',
            coordinates: [point.longitude, point.latitude]
        },
        properties: {
            routePointId: point.routePointId,
            sequence: point.sequence,
            kind,
            label,
            timestamp: point.timestamp,
            speedKph: point.speedKph
        }
    };
}

function fitCamera(entry, features, routeKey) {
    if (entry.routeKey === routeKey) {
        return;
    }

    const bounds = new maplibregl.LngLatBounds();
    let hasBounds = false;

    for (const feature of features) {
        if (feature.geometry.type === 'Point') {
            bounds.extend(feature.geometry.coordinates);
            hasBounds = true;
        }
    }

    if (!hasBounds) {
        entry.routeKey = routeKey;
        return;
    }

    const northEast = bounds.getNorthEast();
    const southWest = bounds.getSouthWest();
    if (northEast.lng === southWest.lng && northEast.lat === southWest.lat) {
        entry.map.easeTo({
            center: bounds.getCenter(),
            zoom: 13,
            duration: 0
        });
    } else {
        entry.map.fitBounds(bounds, {
            padding: 72,
            maxZoom: 15,
            duration: 0
        });
    }

    entry.routeKey = routeKey;
}

function endpointPopup(properties) {
    const speed = properties.speedKph == null ? '' : `<span>${escapeHtml(properties.speedKph)} km/h</span>`;
    return [
        `<strong>${escapeHtml(properties.label)}</strong>`,
        `<span>${escapeHtml(properties.timestamp)}</span>`,
        speed
    ].filter(Boolean).join('<br />');
}

function isCoordinate(longitude, latitude) {
    return Number.isFinite(longitude)
        && Number.isFinite(latitude)
        && longitude >= -180
        && longitude <= 180
        && latitude >= -90
        && latitude <= 90;
}

function escapeHtml(value) {
    return String(value ?? '')
        .replaceAll('&', '&amp;')
        .replaceAll('<', '&lt;')
        .replaceAll('>', '&gt;')
        .replaceAll('"', '&quot;')
        .replaceAll("'", '&#039;');
}
