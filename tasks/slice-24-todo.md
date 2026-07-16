# Slice 24 Todo: Geofence Event History APIs and CSV Export

## Phase 1: Application Contract

- [x] Task 1: Add geofence event history DTOs, queries, repository contract, and service
- [x] Task 2: Add CSV export builder/service

## Phase 2: Infrastructure Read Model

- [x] Task 3: Implement EF geofence event history repository
- [x] Task 4: Add infrastructure repository tests

## Phase 3: API Surface

- [x] Task 5: Add geofence event history endpoints and DI registration
- [x] Task 6: Add E2E API and CSV export tests

## Phase 4: Documentation and Verification

- [x] Task 7: Update docs, project memory, and slice todo
- [x] Task 8: Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-app\`
- [x] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-infra\`
- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice24\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice24\`

## Notes

- This slice reads and exports already persisted geofence events; it does not change event generation semantics.
- JSON and CSV must share the same authorized application query path.
- Event UI, alerts, SignalR event publishing, live-map geofence rendering, polygon geofences, active schedules, and GPS-noise hysteresis remain deferred.
