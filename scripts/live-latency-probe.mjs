#!/usr/bin/env node

const baseUrl = process.env.FLEETY_BASE_URL ?? 'http://127.0.0.1:5128';
const adminEmail = process.env.FLEETY_DEV_ADMIN_EMAIL ?? 'admin@fleety.local';
const adminPassword = process.env.FLEETY_DEV_ADMIN_PASSWORD ?? 'LocalDev123!';
const timeoutMs = Number.parseInt(process.env.FLEETY_PROBE_TIMEOUT_MS ?? '30000', 10);
const headless = process.env.FLEETY_PROBE_HEADLESS !== 'false';

const startedAt = new Date();
const runId = startedAt.toISOString().replaceAll(/[-:.TZ]/g, '').slice(0, 14);
const groupName = process.env.FLEETY_PROBE_GROUP_NAME ?? 'Latency Probe';
const plateNumber = process.env.FLEETY_PROBE_PLATE ?? `LAT-${runId}`;
const externalDeviceId = process.env.FLEETY_PROBE_DEVICE_ID ?? `latency-probe-${runId}`;
const idempotencyKey = process.env.FLEETY_PROBE_IDEMPOTENCY_KEY ?? `latency-probe-${runId}`;

let browser;
let context;
let page;

try {
    const { chromium } = await import('playwright');
    browser = await chromium.launch({ headless });
    context = await browser.newContext();
    page = await context.newPage();

    await post('/dev/bootstrap');
    await signIn();

    const vehicleGroup = await ensureVehicleGroup();
    const vehicle = await createVehicle(vehicleGroup.id);
    const deviceSecret = await createDevice();
    await assignDevice(vehicle.id, deviceSecret.device.id);

    await page.goto(`${baseUrl}/live`, { waitUntil: 'networkidle', timeout: timeoutMs });
    await page.waitForFunction(
        () => window.__fleetyLiveTrackingDiagnostics?.snapshot?.connectionStatus === 'Live',
        null,
        { timeout: timeoutMs });

    const browserEventPromise = page.evaluate(() => new Promise(resolve => {
        window.addEventListener(
            'fleety:live-vehicle-state-updated',
            event => resolve(event.detail),
            { once: true });
    }));

    const telemetrySentAt = new Date();
    const telemetryResponse = await post('/api/ingestion/http/telemetry', {
        headers: {
            authorization: `DeviceKey ${deviceSecret.plaintextSecret}`,
            'idempotency-key': idempotencyKey
        },
        data: {
            deviceId: externalDeviceId,
            timestamp: telemetrySentAt.toISOString(),
            latitude: 35.6892,
            longitude: 51.3890,
            speedKph: 42,
            headingDegrees: 87,
            ignitionOn: true,
            odometerMeters: 12543000,
            engineHoursSeconds: 361200
        },
        expectedStatus: 202
    });

    const browserEvent = await browserEventPromise;
    const diagnostics = await page.evaluate(() => window.__fleetyLiveTrackingDiagnostics.snapshot);
    const serverMetrics = await get('/api/operations/telemetry-latency');

    writeJson({
        status: 'passed',
        baseUrl,
        telemetryAcceptedStatus: telemetryResponse.status(),
        vehicleId: vehicle.id,
        vehicleGroupId: vehicleGroup.id,
        trackingDeviceId: deviceSecret.device.id,
        telemetrySentAt: telemetrySentAt.toISOString(),
        browserEvent,
        diagnostics,
        serverMetrics
    });
} catch (error) {
    writeJson({
        status: 'failed',
        baseUrl,
        error: error instanceof Error ? error.message : String(error)
    });
    process.exitCode = 1;
} finally {
    await browser?.close();
}

async function signIn() {
    const response = await context.request.post(`${baseUrl}/dev/sign-in`, {
        data: {
            email: adminEmail,
            password: adminPassword
        },
        maxRedirects: 0,
        failOnStatusCode: false
    });

    if (response.status() !== 302) {
        throw new Error(`Development sign-in failed with HTTP ${response.status()}: ${await response.text()}`);
    }
}

async function ensureVehicleGroup() {
    const groups = await get('/api/vehicle-groups');
    const existing = groups.find(group => group.name === groupName);
    if (existing) {
        return existing;
    }

    return await post('/api/vehicle-groups', {
        data: {
            name: groupName,
            description: 'Created by live latency probe.'
        },
        expectedStatus: 201
    });
}

async function createVehicle(vehicleGroupId) {
    return await post('/api/vehicles', {
        data: {
            vehicleGroupId,
            plateNumber,
            manufacturer: 'Fleety',
            model: 'Latency Probe',
            productionYear: 2026,
            type: 'Probe',
            fuelType: 'Electric',
            odometer: 12543,
            engineHours: 100.3,
            capacity: 1
        },
        expectedStatus: 201
    });
}

async function createDevice() {
    return await post('/api/devices', {
        data: {
            externalDeviceId,
            protocol: 'http-json'
        },
        expectedStatus: 201
    });
}

async function assignDevice(vehicleId, trackingDeviceId) {
    return await post(`/api/vehicles/${vehicleId}/device-assignment`, {
        data: {
            trackingDeviceId
        },
        expectedStatus: 201
    });
}

async function get(path) {
    const response = await context.request.get(`${baseUrl}${path}`, {
        failOnStatusCode: false,
        timeout: timeoutMs
    });

    if (!response.ok()) {
        throw new Error(`GET ${path} failed with HTTP ${response.status()}: ${await response.text()}`);
    }

    return await response.json();
}

async function post(path, options = {}) {
    const response = await context.request.post(`${baseUrl}${path}`, {
        data: options.data,
        headers: options.headers,
        failOnStatusCode: false,
        timeout: timeoutMs
    });
    const expectedStatus = options.expectedStatus ?? 200;

    if (response.status() !== expectedStatus) {
        throw new Error(`POST ${path} failed with HTTP ${response.status()}: ${await response.text()}`);
    }

    const contentType = response.headers()['content-type'] ?? '';
    return contentType.includes('application/json')
        ? await response.json()
        : response;
}

function writeJson(value) {
    process.stdout.write(`${JSON.stringify(value, null, 2)}\n`);
}
