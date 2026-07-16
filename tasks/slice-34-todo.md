# Slice 34 Todo: Alert Rule Management Foundation

## Phase 1: Domain and Persistence

- [x] Task 1: Add alert rule domain model
- [x] Task 2: Add EF persistence and migration

## Phase 2: Application and API

- [x] Task 3: Add alert rule application service
- [x] Task 4: Add alert rule APIs

## Phase 3: Documentation and Verification

- [x] Task 5: Update docs and project memory
- [x] Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.Domain.Tests/Fleety.Domain.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice34-domain\`
- [x] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice34-app\`
- [x] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice34-infra\`
- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice34-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice34\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice34\`

## Notes

- This slice manages alert rules but does not apply them during ingestion.
- Scope geofence event rules first because geofence alerts are the only active alert source.
- Alert suppression evaluation is planned for the next slice after rule management is durable.
- No UI is planned for this slice; use APIs first.
- Final verification passes with `.artifacts\release-bin-slice34\`: Release build succeeds with 0 warnings and full Release suite passes 371/371 tests.
