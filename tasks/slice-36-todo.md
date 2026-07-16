# Slice 36 Todo: Geofence Boundary Debounce

## Phase 1: Domain State and Options

- [x] Task 1: Add pending transition state to geofence vehicle state
- [x] Task 2: Add geofence processing debounce options

## Phase 2: Persistence

- [x] Task 3: Persist pending transition fields

## Phase 3: Processing Behavior

- [x] Task 4: Apply debounce in `GeofenceProcessor`

## Phase 4: Integration Coverage

- [x] Task 5: Verify ingestion-to-events-to-alerts behavior

## Phase 5: Documentation and Verification

- [x] Task 6: Update docs and project memory
- [x] Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.Domain.Tests/Fleety.Domain.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice36-domain\`
- [x] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice36-infra\`
- [x] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice36-processing\`
- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice36-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice36\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice36\`

## Notes

- This slice debounces geofence events before realtime publishing and alert creation.
- First observation remains state-only with no event.
- Confirmed events use the confirming telemetry record and timestamp.
- A zero-second debounce window preserves immediate transition behavior.
- Default debounce duration is 60 seconds.
- Focused verification passed: Domain 98/98, Infrastructure 42/42, Processing 34/34, and E2E 126/126.
- Final verification passed: Release build 0 warnings; full Release suite 389/389.
