# Slice 35 Todo: Alert Rule Evaluation and Suppression

## Phase 1: Alert Schema and Read Model

- [x] Task 1: Add alert rule link to alerts

## Phase 2: Rule Matching and Suppression Queries

- [x] Task 2: Add alert-rule evaluation repository query
- [x] Task 3: Add active alert suppression query

## Phase 3: Processing Behavior

- [x] Task 4: Apply rules in `GeofenceAlertCreator`

## Phase 4: Documentation and Verification

- [x] Task 5: Update docs and project memory
- [x] Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.Domain.Tests/Fleety.Domain.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice35-domain\`
- [x] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice35-infra\`
- [x] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice35-processing\`
- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice35-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice35\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice35\`

## Notes

- This slice changes geofence alert creation from unconditional to rule-driven.
- Seed active matching alert rules in tests where geofence alerts are expected.
- A suppression window of `0` means no suppression beyond source-event idempotency.
- Multiple active matching rules can create multiple alerts for one geofence event.
- Focused verification passed: Domain 93/93, Infrastructure 41/41, Processing 30/30, and E2E 125/125.
- Final verification passed: Release build 0 warnings; full Release suite 378/378.
