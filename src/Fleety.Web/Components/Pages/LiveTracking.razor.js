const signalrScriptUrl = '/vendor/signalr/signalr.min.js';
const onVehicleStateUpdated = 'OnVehicleStateUpdated';
const onGeofenceEventOccurred = 'OnGeofenceEventOccurred';
const onLiveConnectionStatusChanged = 'OnLiveConnectionStatusChanged';
const vehicleStateUpdated = 'VehicleStateUpdated';
const geofenceEventOccurred = 'GeofenceEventOccurred';
const subscribeOrganization = 'SubscribeOrganization';
const unsubscribeOrganization = 'UnsubscribeOrganization';

const clients = new WeakMap();
let signalrLoadPromise;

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
            try {
                await this.#dotNetRef.invokeMethodAsync(onVehicleStateUpdated, message);
            } catch {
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
        try {
            await this.#dotNetRef.invokeMethodAsync(onLiveConnectionStatusChanged, status, message);
        } catch {
        }
    }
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
