const signalrScriptUrl = '/vendor/signalr/signalr.min.js';
const onVehicleStateUpdated = 'OnVehicleStateUpdated';
const onGeofenceEventOccurred = 'OnGeofenceEventOccurred';
const onLiveConnectionStatusChanged = 'OnLiveConnectionStatusChanged';
const vehicleStateUpdated = 'VehicleStateUpdated';
const geofenceEventOccurred = 'GeofenceEventOccurred';
const subscribeOrganization = 'SubscribeOrganization';
const unsubscribeOrganization = 'UnsubscribeOrganization';
const diagnosticsGlobalName = '__fleetyLiveTrackingDiagnostics';
const vehicleUpdateAppliedEventName = 'fleety:live-vehicle-state-updated';
const maxRecentUpdates = 50;

const clients = new WeakMap();
let signalrLoadPromise;
const diagnostics = ensureDiagnostics();

export async function initialize(dotNetRef) {
    await ensureSignalR();

    const client = new LiveTrackingRealtimeClient(dotNetRef);
    clients.set(dotNetRef, client);
    await client.start();
}

export async function dispose(dotNetRef) {
    const client = clients.get(dotNetRef);
    if (!client) {
        return;
    }

    await client.dispose();
    clients.delete(dotNetRef);
}

class LiveTrackingRealtimeClient {
    #dotNetRef;
    #connection;

    constructor(dotNetRef) {
        this.#dotNetRef = dotNetRef;
        this.#connection = new signalR.HubConnectionBuilder()
            .withUrl('/hubs/live-tracking')
            .withAutomaticReconnect()
            .build();

        this.#connection.on(vehicleStateUpdated, async message => {
            const receipt = diagnostics.recordVehicleUpdateReceived(message);
            try {
                await this.#dotNetRef.invokeMethodAsync(onVehicleStateUpdated, message);
                diagnostics.recordVehicleUpdateApplied(receipt);
            } catch {
                diagnostics.recordVehicleUpdateFailed(receipt);
                // The Blazor circuit may have disconnected while the hub still had an update in flight.
            }
        });

        this.#connection.on(geofenceEventOccurred, async message => {
            try {
                await this.#dotNetRef.invokeMethodAsync(onGeofenceEventOccurred, message);
            } catch {
                // The Blazor circuit may have disconnected while the hub still had an update in flight.
            }
        });

        this.#connection.onreconnecting(async error => {
            await this.#setStatus('Reconnecting', error?.message ?? null);
        });

        this.#connection.onreconnected(async () => {
            await this.#subscribe();
            await this.#setStatus('Live', null);
        });

        this.#connection.onclose(async error => {
            await this.#setStatus('Offline', error?.message ?? null);
        });
    }

    async start() {
        await this.#setStatus('Connecting', null);
        try {
            await this.#connection.start();
            await this.#subscribe();
            await this.#setStatus('Live', null);
        } catch (error) {
            await this.#setStatus('Offline', error?.message ?? String(error));
            throw error;
        }
    }

    async dispose() {
        try {
            if (this.#connection.state === signalR.HubConnectionState.Connected) {
                await this.#connection.invoke(unsubscribeOrganization);
            }
        } catch {
            // Disposal should not fail the Blazor component when the hub is already gone.
        }

        try {
            await this.#connection.stop();
        } catch {
        }
    }

    async #subscribe() {
        if (this.#connection.state === signalR.HubConnectionState.Connected) {
            await this.#connection.invoke(subscribeOrganization);
        }
    }

    async #setStatus(status, message) {
        diagnostics.recordConnectionStatus(status, message);
        try {
            await this.#dotNetRef.invokeMethodAsync(onLiveConnectionStatusChanged, status, message);
        } catch {
        }
    }
}

function ensureDiagnostics() {
    if (window[diagnosticsGlobalName]) {
        return window[diagnosticsGlobalName];
    }

    const state = {
        connectionStatus: 'NotStarted',
        connectionMessage: null,
        lastStatusChangedAt: null,
        receivedVehicleUpdateCount: 0,
        appliedVehicleUpdateCount: 0,
        failedVehicleUpdateCount: 0,
        lastVehicleUpdate: null,
        recentVehicleUpdates: []
    };

    const api = {
        get snapshot() {
            return structuredCloneOrFallback(state);
        },

        recordConnectionStatus(status, message) {
            state.connectionStatus = status;
            state.connectionMessage = message ?? null;
            state.lastStatusChangedAt = new Date().toISOString();
        },

        recordVehicleUpdateReceived(message) {
            const receivedAt = new Date();
            const receivedAtMs = performance.now();
            const update = {
                vehicleId: message?.vehicleId ?? null,
                status: message?.status ?? null,
                telemetryReceivedAt: message?.receivedAt ?? null,
                serverProcessedAt: message?.updatedAt ?? null,
                serverPublishedAt: message?.publishedAt ?? null,
                browserReceivedAt: receivedAt.toISOString(),
                browserAppliedAt: null,
                receiveToBrowserMilliseconds: millisecondsBetween(message?.receivedAt, receivedAt),
                publishToBrowserMilliseconds: millisecondsBetween(message?.publishedAt, receivedAt),
                browserApplyMilliseconds: null,
                applied: false,
                failed: false,
                receivedAtMs
            };

            state.receivedVehicleUpdateCount += 1;
            state.lastVehicleUpdate = update;
            state.recentVehicleUpdates.unshift(update);
            if (state.recentVehicleUpdates.length > maxRecentUpdates) {
                state.recentVehicleUpdates.length = maxRecentUpdates;
            }

            return update;
        },

        recordVehicleUpdateApplied(update) {
            const appliedAt = new Date();
            update.browserAppliedAt = appliedAt.toISOString();
            update.browserApplyMilliseconds = Math.max(0, performance.now() - update.receivedAtMs);
            update.applied = true;
            state.appliedVehicleUpdateCount += 1;
            dispatchVehicleUpdateApplied(update);
        },

        recordVehicleUpdateFailed(update) {
            update.failed = true;
            state.failedVehicleUpdateCount += 1;
            dispatchVehicleUpdateApplied(update);
        }
    };

    window[diagnosticsGlobalName] = api;
    return api;
}

function dispatchVehicleUpdateApplied(update) {
    window.dispatchEvent(new CustomEvent(vehicleUpdateAppliedEventName, {
        detail: sanitizedUpdate(update)
    }));
}

function millisecondsBetween(start, end) {
    const startMilliseconds = Date.parse(start ?? '');
    if (!Number.isFinite(startMilliseconds)) {
        return null;
    }

    return Math.max(0, end.getTime() - startMilliseconds);
}

function sanitizedUpdate(update) {
    const { receivedAtMs, ...safeUpdate } = update;
    return { ...safeUpdate };
}

function structuredCloneOrFallback(value) {
    if (window.structuredClone) {
        return window.structuredClone(value);
    }

    return JSON.parse(JSON.stringify(value));
}

async function ensureSignalR() {
    if (window.signalR) {
        return;
    }

    if (!signalrLoadPromise) {
        signalrLoadPromise = new Promise((resolve, reject) => {
            const script = document.createElement('script');
            script.src = signalrScriptUrl;
            script.async = true;
            script.onload = () => resolve();
            script.onerror = () => reject(new Error('Local SignalR client script could not be loaded.'));
            document.head.appendChild(script);
        });
    }

    await signalrLoadPromise;

    if (!window.signalR) {
        throw new Error('SignalR client loaded without exposing the client library.');
    }
}
