# Slice 31 Todo: Realtime Geofence Event Publishing

## Phase 1: Application Realtime Contract

- [x] Task 1: Add geofence event realtime DTO and publisher interface
- [x] Task 2: Adapt geofence processing to expose persisted transition events
- [x] Task 3: Publish geofence events from telemetry ingestion after persistence

## Phase 2: SignalR Publisher

- [x] Task 4: Add `SignalRGeofenceEventPublisher`
- [x] Task 5: Register publisher in Web composition
- [x] Task 6: Add realtime publisher tests

## Phase 3: Live UI Event Feed

- [x] Task 7: Extend browser SignalR client for geofence events
- [x] Task 8: Add recent geofence event feed to `/live`
- [x] Task 9: Add live UI smoke coverage

## Phase 4: Docs and Verification

- [x] Task 10: Update docs and project memory
- [x] Task 11: Run final verification and runtime smoke checks

## Verification Commands

- [x] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice31-processing\`
- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice31-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice31\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice31\`

## Notes

- This slice adds realtime delivery for already persisted geofence entered/exited events.
- Reuse `/hubs/live-tracking`; do not add a second hub.
- Alert rules, alert persistence, acknowledgement workflow, and GPS-noise hysteresis remain deferred.
- Realtime delivery is best-effort; `fleety.geofence_events` remains the durable source of truth.
- Runtime smoke passed: `/dev/bootstrap` returned `200`, signed-in `/live` returned `200`, the geofence event feed markup was present, and `LiveTracking.razor.js` served the `GeofenceEventOccurred` handler.
