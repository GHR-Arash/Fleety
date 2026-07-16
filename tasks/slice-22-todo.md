# Slice 22 Todo: Circular Geofence Foundation

## Phase 1: Domain and Contracts

- [x] Task 1: Add geofence domain model and validation tests
- [x] Task 2: Add application DTOs, requests, repository interface, and service

## Phase 2: Persistence and APIs

- [x] Task 3: Add EF mapping, migration, and infrastructure repository
- [x] Task 4: Add geofence endpoint and DI registration
- [x] Task 5: Add API tests for auth, isolation, validation, CRUD, and status changes

## Phase 3: Documentation and Verification

- [x] Task 6: Update docs, project memory, and slice todo
- [x] Task 7: Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice22-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice22\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice22\`

## Notes

- This slice is geofence management foundation only.
- Geofence entry/exit events, live-map rendering, alerts, and CSV export remain follow-up slices.
- Polygon geofences remain deferred.
