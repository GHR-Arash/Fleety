const maplibreScriptUrl = '/vendor/maplibre/maplibre-gl.js';
const maplibreCssUrl = '/vendor/maplibre/maplibre-gl.css';
const onMapCenterSelected = 'OnMapCenterSelected';
const defaultCenter = [51.389, 35.6892];

const maps = new WeakMap();
let maplibreLoadPromise;

export async function initialize(element, dotNetRef) {
    if (!element) {
        throw new Error('Geofence editor map element was not available.');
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
        console.warn('Geofence editor map asset or tile error.', event?.error ?? event);
    });

    await new Promise(resolve => {
        map.once('load', resolve);
    });

    addSourcesAndLayers(map);

    const clickHandler = async event => {
        try {
            await dotNetRef.invokeMethodAsync(onMapCenterSelected, event.lngLat.lng, event.lngLat.lat);
        } catch {
            // The Blazor Server circuit may disconnect while the browser still has the map.
        }
    };

    map.on('click', clickHandler);
    maps.set(element, {
        map,
        clickHandler,
        cameraKey: null
    });
}

export function update(element, state) {
    const entry = maps.get(element);
    if (!entry) {
        return;
    }

    const contextFeatures = toContextFeatures(state?.contextGeofences ?? []);
    setSourceData(entry.map, 'geofence-editor-context', {
        type: 'FeatureCollection',
        features: contextFeatures
    });

    const draftFeatures = toDraftFeatures(state?.draft, state?.draftPolygon);
    setSourceData(entry.map, 'geofence-editor-draft', {
        type: 'FeatureCollection',
        features: draftFeatures
    });

    fitCamera(entry, state?.draft, state?.draftPolygon, contextFeatures);
}

export function dispose(element) {
    const entry = maps.get(element);
    if (!entry) {
        return;
    }

    entry.map.off('click', entry.clickHandler);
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
    map.addSource('geofence-editor-context', emptyFeatureCollectionSource());
    map.addSource('geofence-editor-draft', emptyFeatureCollectionSource());

    map.addLayer({
        id: 'geofence-editor-context-fills',
        type: 'fill',
        source: 'geofence-editor-context',
        filter: ['==', ['get', 'featureType'], 'area'],
        paint: {
            'fill-color': [
                'match',
                ['get', 'status'],
                'Active', '#2b6cb0',
                '#6a4b16'
            ],
            'fill-opacity': 0.08
        }
    });

    map.addLayer({
        id: 'geofence-editor-context-outlines',
        type: 'line',
        source: 'geofence-editor-context',
        filter: ['==', ['get', 'featureType'], 'area'],
        paint: {
            'line-color': [
                'match',
                ['get', 'status'],
                'Active', '#2b6cb0',
                '#6a4b16'
            ],
            'line-width': 1.5,
            'line-opacity': 0.54,
            'line-dasharray': [2, 1.5]
        }
    });

    map.addLayer({
        id: 'geofence-editor-draft-fill',
        type: 'fill',
        source: 'geofence-editor-draft',
        filter: ['==', ['get', 'featureType'], 'area'],
        paint: {
            'fill-color': '#176b87',
            'fill-opacity': 0.2
        }
    });

    map.addLayer({
        id: 'geofence-editor-draft-outline',
        type: 'line',
        source: 'geofence-editor-draft',
        filter: ['==', ['get', 'featureType'], 'area'],
        paint: {
            'line-color': '#176b87',
            'line-width': 3,
            'line-opacity': 0.9
        }
    });

    map.addLayer({
        id: 'geofence-editor-center',
        type: 'circle',
        source: 'geofence-editor-draft',
        filter: ['==', ['get', 'featureType'], 'center'],
        paint: {
            'circle-radius': 7,
            'circle-color': '#ffffff',
            'circle-stroke-color': '#176b87',
            'circle-stroke-width': 3
        }
    });

    map.addLayer({
        id: 'geofence-editor-context-labels',
        type: 'symbol',
        source: 'geofence-editor-context',
        filter: ['==', ['get', 'featureType'], 'label'],
        layout: {
            'text-field': ['get', 'name'],
            'text-size': 11,
            'text-anchor': 'center',
            'text-allow-overlap': false
        },
        paint: {
            'text-color': '#31414b',
            'text-halo-color': '#ffffff',
            'text-halo-width': 1.5
        }
    });

    map.getCanvas().style.cursor = 'crosshair';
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

function toDraftFeatures(draft, draftPolygon) {
    if (isPolygon(draftPolygon)) {
        return toPolygonFeatures({
            geofenceId: draftPolygon.geofenceId,
            name: 'Draft polygon',
            status: 'Active',
            polygonVertices: draftPolygon.vertices
        }, true);
    }

    if (!isCircle(draft)) {
        return [];
    }

    return [
        {
            type: 'Feature',
            geometry: {
                type: 'Polygon',
                coordinates: [toCircleCoordinates(
                    draft.centerLongitude,
                    draft.centerLatitude,
                    draft.radiusMeters)]
            },
            properties: {
                featureType: 'area',
                geofenceId: draft.geofenceId,
                radiusMeters: draft.radiusMeters
            }
        },
        {
            type: 'Feature',
            geometry: {
                type: 'Point',
                coordinates: [draft.centerLongitude, draft.centerLatitude]
            },
            properties: {
                featureType: 'center',
                geofenceId: draft.geofenceId
            }
        }
    ];
}

function toContextFeatures(geofences) {
    const features = [];

    for (const geofence of geofences) {
        if (geofence.shapeType === 'Polygon') {
            features.push(...toPolygonFeatures(geofence, false));
            continue;
        }

        if (!isCircle(geofence)) {
            continue;
        }

        const properties = {
            featureType: 'area',
            geofenceId: geofence.geofenceId,
            name: geofence.name,
            status: geofence.status,
            radiusMeters: geofence.radiusMeters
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

function toPolygonFeatures(geofence, isDraft) {
    const coordinates = toValidPolygonCoordinates(geofence.polygonVertices ?? []);
    if (coordinates.length === 0) {
        return [];
    }

    const properties = {
        featureType: 'area',
        shapeType: 'Polygon',
        geofenceId: geofence.geofenceId,
        name: geofence.name,
        status: geofence.status
    };

    const features = [];
    if (coordinates.length >= 3) {
        features.push({
            type: 'Feature',
            geometry: {
                type: 'Polygon',
                coordinates: [closeRing(coordinates)]
            },
            properties
        });
    }

    if (coordinates.length >= 2) {
        features.push({
            type: 'Feature',
            geometry: {
                type: 'LineString',
                coordinates
            },
            properties: {
                ...properties,
                featureType: 'area'
            }
        });
    }

    if (isDraft) {
        for (let index = 0; index < coordinates.length; index += 1) {
            features.push({
                type: 'Feature',
                geometry: {
                    type: 'Point',
                    coordinates: coordinates[index]
                },
                properties: {
                    ...properties,
                    featureType: 'center',
                    name: String(index + 1)
                }
            });
        }
    }

    if (!isDraft && coordinates.length >= 3) {
        features.push({
            type: 'Feature',
            geometry: {
                type: 'Point',
                coordinates: polygonLabelCoordinate(coordinates)
            },
            properties: {
                ...properties,
                featureType: 'label'
            }
        });
    }

    return features;
}

function fitCamera(entry, draft, draftPolygon, contextFeatures) {
    const cameraKey = [
        draft?.centerLongitude ?? '',
        draft?.centerLatitude ?? '',
        draft?.radiusMeters ?? '',
        toValidPolygonCoordinates(draftPolygon?.vertices ?? []).flat().join(','),
        contextFeatures.length
    ].join(':');

    if (entry.cameraKey === cameraKey) {
        return;
    }

    const bounds = new maplibregl.LngLatBounds();
    let hasBounds = false;

    if (isCircle(draft)) {
        for (const coordinate of toCircleCoordinates(draft.centerLongitude, draft.centerLatitude, draft.radiusMeters)) {
            bounds.extend(coordinate);
            hasBounds = true;
        }
    } else if (isPolygon(draftPolygon)) {
        for (const coordinate of toValidPolygonCoordinates(draftPolygon.polygonVertices ?? draftPolygon.vertices ?? [])) {
            bounds.extend(coordinate);
            hasBounds = true;
        }
    } else {
        for (const feature of contextFeatures) {
            if (feature.geometry.type === 'Point') {
                bounds.extend(feature.geometry.coordinates);
                hasBounds = true;
            } else if (feature.geometry.type === 'Polygon') {
                for (const coordinate of feature.geometry.coordinates[0] ?? []) {
                    bounds.extend(coordinate);
                    hasBounds = true;
                }
            }
        }
    }

    if (!hasBounds) {
        entry.cameraKey = cameraKey;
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
            padding: 64,
            maxZoom: 15,
            duration: 0
        });
    }

    entry.cameraKey = cameraKey;
}

function isCircle(circle) {
    return circle
        && isCoordinate(circle.centerLongitude, circle.centerLatitude)
        && Number.isFinite(circle.radiusMeters)
        && circle.radiusMeters > 0;
}

function isPolygon(polygon) {
    return polygon && toValidPolygonCoordinates(polygon.polygonVertices ?? polygon.vertices ?? []).length >= 2;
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
