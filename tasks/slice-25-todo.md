# Slice 25 Todo: Geofence Event History UI

## Phase 1: Page Foundation

- [x] Task 1: Add protected `/geofence-events` page shell
- [x] Task 2: Load filter options and event preview rows
- [x] Task 3: Add filter controls, Apply, Reset, states, and export URL

## Phase 2: Navigation and Tests

- [x] Task 4: Add Geofence Events navigation link
- [x] Task 5: Extend UI smoke tests with deterministic geofence event data

## Phase 3: Documentation and Verification

- [x] Task 6: Update docs and project memory
- [x] Task 7: Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice25-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice25\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice25\`

## Notes

- This slice adds the user-facing event history page for already persisted geofence events.
- JSON and CSV event reads must continue to share the existing authorized application query path.
- Live-map geofence rendering, alerts, SignalR event publishing, polygon geofences, active schedules, and GPS-noise hysteresis remain deferred.
