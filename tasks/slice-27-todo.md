# Slice 27 Todo: Live Map Circular Geofence Rendering

## Phase 1: Live Page State

- [x] Task 1: Load active geofences in `/live`
- [x] Task 2: Add show/hide geofences toggle and filtered map state
- [x] Task 3: Pass geofence data into `LiveMap`

## Phase 2: Map Rendering

- [x] Task 4: Add geofence map records to `LiveMap.razor`
- [x] Task 5: Render circle overlays and labels in `LiveMap.razor.js`
- [x] Task 6: Add geofence popup/hover behavior

## Phase 3: Tests, Docs, Verification

- [x] Task 7: Extend UI smoke tests
- [x] Task 8: Update docs and project memory
- [x] Task 9: Run final verification and browser smoke check

## Verification Commands

- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice27-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice27\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice27\`

## Notes

- This slice renders existing active circular geofences on `/live`.
- Map drawing/editing, polygon geofences, alerts, SignalR geofence event publishing, active schedules, and GPS-noise hysteresis remain deferred.
- Follow-on sequence: map-based circle drawing/editing, then polygon backend foundation, then polygon drawing/editing.
