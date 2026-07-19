#!/usr/bin/env node

const baseUrl = process.env.FLEETY_BASE_URL ?? 'http://127.0.0.1:5128';
const adminEmail = process.env.FLEETY_DEV_ADMIN_EMAIL ?? 'admin@fleety.local';
const adminPassword = process.env.FLEETY_DEV_ADMIN_PASSWORD ?? 'LocalDev123!';
const timeoutMs = readPositiveIntegerOption('timeout-ms', process.env.FLEETY_PROBE_TIMEOUT_MS, 30000);
const headless = process.env.FLEETY_PROBE_HEADLESS !== 'false';
const vehicleCount = readPositiveIntegerOption('vehicles', process.env.FLEETY_PROBE_VEHICLE_COUNT, 1);
const samplesPerVehicle = readPositiveIntegerOption('samples-per-vehicle', process.env.FLEETY_PROBE_SAMPLES_PER_VEHICLE, 1);
const concurrency = readPositiveIntegerOption('concurrency', process.env.FLEETY_PROBE_CONCURRENCY, 10);
const outputEventLimit = readNonNegativeIntegerOption(
    'output-event-limit',
    process.env.FLEETY_PROBE_OUTPUT_EVENT_LIMIT,
    10);
const browserExecutablePath = readStringOption(
    'browser-executable-path',
    process.env.FLEETY_PROBE_BROWSER_EXECUTABLE_PATH);

const startedAt = new Date();
const runId = startedAt.toISOString().replaceAll(/[-:.TZ]/g, '').slice(0, 14);
const groupName = process.env.FLEETY_PROBE_GROUP_NAME ?? 'Latency Probe';
const runSuffix = `${runId}-${process.pid}`;
const totalTelemetryPosts = vehicleCount * samplesPerVehicle;

let browser;
let context;
let page;

try {
    const { chromium } = await import('playwright');
    browser = await chromium.launch({
        headless,
        executablePath: browserExecutablePath
    });
    context = await browser.newContext();
    page = await context.newPage();

    await post('/dev/bootstrap');
    await signIn();

    const vehicleGroup = await ensureVehicleGroup();
    const probeVehicles = [];
    for (let index = 0; index < vehicleCount; index += 1) {
        const vehicle = await createVehicle(vehicleGroup.id, index);
        const deviceSecret = await createDevice(index);
        await assignDevice(vehicle.id, deviceSecret.device.id);
        probeVehicles.push({ vehicle, deviceSecret, index });
    }

    await page.goto(`${baseUrl}/live`, { waitUntil: 'networkidle', timeout: timeoutMs });
    await page.waitForFunction(
        () => window.__fleetyLiveTrackingDiagnostics?.snapshot?.connectionStatus === 'Live',
        null,
        { timeout: timeoutMs });

    const browserEventsPromise = collectBrowserEvents(totalTelemetryPosts);

    const telemetryStartedAt = new Date();
    const telemetryResponses = await postTelemetryBurst(probeVehicles);

    const browserEvents = await browserEventsPromise;
    const diagnostics = await page.evaluate(() => window.__fleetyLiveTrackingDiagnostics.snapshot);
    const serverMetrics = await get('/api/operations/telemetry-latency');
    const latencySummary = summarizeRun(telemetryResponses, browserEvents, diagnostics);
    const outputDiagnostics = limitDiagnostics(diagnostics, outputEventLimit);

    writeJson({
        status: latencySummary.missedBrowserUpdateCount === 0 ? 'passed' : 'partial',
        baseUrl,
        mode: totalTelemetryPosts === 1 ? 'single' : 'load',
        vehicleCount,
        samplesPerVehicle,
        concurrency,
        totalTelemetryPosts,
        telemetryAcceptedCount: telemetryResponses.filter(response => response.status === 202).length,
        vehicleGroupId: vehicleGroup.id,
        telemetryStartedAt: telemetryStartedAt.toISOString(),
        telemetryCompletedAt: new Date().toISOString(),
        firstVehicleId: probeVehicles[0]?.vehicle.id ?? null,
        firstTrackingDeviceId: probeVehicles[0]?.deviceSecret.device.id ?? null,
        browserEvent: browserEvents[0] ?? null,
        browserEvents: browserEvents.slice(0, outputEventLimit),
        browserEventOutputLimit: outputEventLimit,
        latencySummary,
        diagnostics: outputDiagnostics,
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

function readPositiveIntegerOption(name, environmentValue, defaultValue) {
    const argumentPrefix = `--${name}=`;
    const argumentValue = process.argv.find(argument => argument.startsWith(argumentPrefix))?.slice(argumentPrefix.length);
    const rawValue = argumentValue ?? environmentValue;
    if (rawValue === undefined || rawValue === null || rawValue === '') {
        return defaultValue;
    }

    const value = Number.parseInt(rawValue, 10);
    if (!Number.isFinite(value) || value <= 0) {
        writeJson({
            status: 'failed',
            baseUrl,
            error: `${name} must be a positive integer.`
        });
        process.exit(1);
    }

    return value;
}

function readNonNegativeIntegerOption(name, environmentValue, defaultValue) {
    const argumentPrefix = `--${name}=`;
    const argumentValue = process.argv.find(argument => argument.startsWith(argumentPrefix))?.slice(argumentPrefix.length);
    const rawValue = argumentValue ?? environmentValue;
    if (rawValue === undefined || rawValue === null || rawValue === '') {
        return defaultValue;
    }

    const value = Number.parseInt(rawValue, 10);
    if (!Number.isFinite(value) || value < 0) {
        writeJson({
            status: 'failed',
            baseUrl,
            error: `${name} must be a non-negative integer.`
        });
        process.exit(1);
    }

    return value;
}

function readStringOption(name, environmentValue) {
    const argumentPrefix = `--${name}=`;
    const argumentValue = process.argv.find(argument => argument.startsWith(argumentPrefix))?.slice(argumentPrefix.length);
    const rawValue = argumentValue ?? environmentValue;
    return rawValue && rawValue.trim() !== ''
        ? rawValue.trim()
        : undefined;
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

async function createVehicle(vehicleGroupId, index) {
    const plateNumber = process.env.FLEETY_PROBE_PLATE && vehicleCount === 1
        ? process.env.FLEETY_PROBE_PLATE
        : `LAT-${runSuffix}-${index + 1}`;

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

async function createDevice(index) {
    const externalDeviceId = process.env.FLEETY_PROBE_DEVICE_ID && vehicleCount === 1
        ? process.env.FLEETY_PROBE_DEVICE_ID
        : `latency-probe-${runSuffix}-${index + 1}`;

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

function collectBrowserEvents(expectedCount) {
    return page.evaluate(
        ({ expectedCount, timeoutMs }) => new Promise(resolve => {
            const events = [];
            const timeout = window.setTimeout(finish, timeoutMs);

            function finish() {
                window.clearTimeout(timeout);
                window.removeEventListener('fleety:live-vehicle-state-updated', onUpdate);
                resolve(events);
            }

            function onUpdate(event) {
                events.push(event.detail);
                if (events.length >= expectedCount) {
                    finish();
                }
            }

            window.addEventListener('fleety:live-vehicle-state-updated', onUpdate);
        }),
        { expectedCount, timeoutMs });
}

async function postTelemetryBurst(probeVehicles) {
    const work = [];
    for (const probeVehicle of probeVehicles) {
        for (let sampleIndex = 0; sampleIndex < samplesPerVehicle; sampleIndex += 1) {
            work.push({ ...probeVehicle, sampleIndex });
        }
    }

    return await runWithConcurrency(work, concurrency, postTelemetry);
}

async function postTelemetry(workItem) {
    const telemetrySentAt = new Date();
    const deviceId = workItem.deviceSecret.device.externalDeviceId;
    const idempotencyKey = process.env.FLEETY_PROBE_IDEMPOTENCY_KEY && totalTelemetryPosts === 1
        ? process.env.FLEETY_PROBE_IDEMPOTENCY_KEY
        : `latency-probe-${runSuffix}-${workItem.index + 1}-${workItem.sampleIndex + 1}`;

    const response = await post('/api/ingestion/http/telemetry', {
        headers: {
            authorization: `DeviceKey ${workItem.deviceSecret.plaintextSecret}`,
            'idempotency-key': idempotencyKey
        },
        data: {
            deviceId,
            timestamp: telemetrySentAt.toISOString(),
            latitude: 35.6892 + (workItem.index * 0.0001),
            longitude: 51.3890 + (workItem.sampleIndex * 0.0001),
            speedKph: 42 + (workItem.sampleIndex % 5),
            headingDegrees: (87 + workItem.sampleIndex) % 360,
            ignitionOn: true,
            odometerMeters: 12543000 + (workItem.sampleIndex * 100),
            engineHoursSeconds: 361200 + (workItem.sampleIndex * 60)
        },
        expectedStatus: 202
    });

    return {
        status: response.status(),
        vehicleId: workItem.vehicle.id,
        trackingDeviceId: workItem.deviceSecret.device.id,
        sampleIndex: workItem.sampleIndex,
        telemetrySentAt: telemetrySentAt.toISOString()
    };
}

async function runWithConcurrency(items, limit, worker) {
    const results = new Array(items.length);
    let nextIndex = 0;
    const workerCount = Math.min(limit, items.length);

    await Promise.all(Array.from({ length: workerCount }, async () => {
        while (nextIndex < items.length) {
            const index = nextIndex;
            nextIndex += 1;
            results[index] = await worker(items[index]);
        }
    }));

    return results;
}

function summarizeRun(telemetryResponses, browserEvents, diagnostics) {
    const expectedVehicleIds = new Set(telemetryResponses.map(response => response.vehicleId));
    const updatedVehicleIds = new Set(browserEvents.map(event => event.vehicleId).filter(Boolean));
    const missedVehicleIds = [...expectedVehicleIds].filter(vehicleId => !updatedVehicleIds.has(vehicleId));

    return {
        browserEventCount: browserEvents.length,
        uniqueUpdatedVehicleCount: updatedVehicleIds.size,
        missedBrowserUpdateCount: Math.max(0, telemetryResponses.length - browserEvents.length),
        missedVehicleIds: missedVehicleIds.slice(0, outputEventLimit),
        missedVehicleIdOutputLimit: outputEventLimit,
        receiveToBrowserMilliseconds: summarizeNumbers(browserEvents.map(event => event.receiveToBrowserMilliseconds)),
        publishToBrowserMilliseconds: summarizeNumbers(browserEvents.map(event => event.publishToBrowserMilliseconds)),
        browserApplyMilliseconds: summarizeNumbers(browserEvents.map(event => event.browserApplyMilliseconds)),
        diagnosticsReceivedVehicleUpdateCount: diagnostics.receivedVehicleUpdateCount,
        diagnosticsAppliedVehicleUpdateCount: diagnostics.appliedVehicleUpdateCount,
        diagnosticsFailedVehicleUpdateCount: diagnostics.failedVehicleUpdateCount
    };
}

function limitDiagnostics(diagnostics, limit) {
    return {
        ...diagnostics,
        recentVehicleUpdates: diagnostics.recentVehicleUpdates?.slice(0, limit) ?? []
    };
}

function summarizeNumbers(values) {
    const numbers = values
        .filter(value => Number.isFinite(value))
        .sort((left, right) => left - right);

    if (numbers.length === 0) {
        return {
            count: 0,
            min: null,
            average: null,
            p95: null,
            max: null
        };
    }

    return {
        count: numbers.length,
        min: numbers[0],
        average: numbers.reduce((sum, value) => sum + value, 0) / numbers.length,
        p95: numbers[Math.ceil(numbers.length * 0.95) - 1],
        max: numbers[numbers.length - 1]
    };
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
