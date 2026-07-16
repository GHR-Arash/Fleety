# Slice 26 Todo: Geofence Management UI

## Phase 1: Page Foundation

- [x] Task 1: Add protected `/geofences` page shell and nav link
- [x] Task 2: Load geofences and vehicle groups
- [x] Task 3: Render geofence list with assignment summaries and status actions

## Phase 2: Manage Workflow

- [x] Task 4: Add create/edit form with validation and group assignment checkboxes
- [x] Task 5: Wire save, edit, cancel, activate, and deactivate behavior
- [x] Task 6: Extend UI smoke tests with deterministic geofence data

## Phase 3: Documentation and Verification

- [x] Task 7: Update docs and project memory
- [x] Task 8: Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice26-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice26\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice26\`

## Notes

- This slice adds browser management for existing circular geofence APIs and group assignment behavior.
- Geofences remain assigned to vehicle groups, not directly to vehicles.
- Map drawing, live-map geofence rendering, alerts, SignalR event publishing, active schedules, GPS-noise hysteresis, and polygon geofences remain deferred.
