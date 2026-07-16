# Slice 23 Todo: Geofence Entry/Exit Event Processing

## Phase 1: Domain and Contracts

- [x] Task 1: Add geofence event/state domain model and tests
- [x] Task 2: Add application repository and processor contracts

## Phase 2: Processing and Persistence

- [x] Task 3: Add EF mapping, migration, and infrastructure repository
- [x] Task 4: Implement geofence processor
- [x] Task 5: Add processing tests

## Phase 3: Ingestion Integration

- [x] Task 6: Wire geofence processing into accepted HTTP telemetry ingestion
- [x] Task 7: Add E2E ingestion tests for geofence events

## Phase 4: Documentation and Verification

- [x] Task 8: Update docs, project memory, and slice todo
- [x] Task 9: Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice23-processing\`
- [x] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice23-infra\`
- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice23-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice23\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice23\`

## Notes

- First observation establishes geofence inside/outside state and does not emit an event.
- This slice persists event history but does not add event read APIs, UI, CSV export, alerts, live-map geofence rendering, or polygon geofences.
- If EF CLI migration generation is blocked by NuGet signature metadata again, document the manual migration path and verify with build/tests.
