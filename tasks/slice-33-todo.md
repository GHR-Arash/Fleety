# Slice 33 Todo: Alert Workflow Review Hardening

## Phase 1: Authorization Correctness

- [x] Task 1: Fix alert read vehicle-group filtering

## Phase 2: Lifecycle Error Handling

- [x] Task 2: Add controlled invalid-transition result
- [x] Task 3: Make no-op alert actions audit-clean

## Phase 3: Documentation and Verification

- [x] Task 4: Update project memory
- [x] Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice33-infra\`
- [x] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice33-app\`
- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice33-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice33\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice33\`

## Notes

- This is a stabilization slice before new alert features.
- No schema migration is expected.
- Alert historical authorization should use `Alert.VehicleGroupId`.
- Invalid lifecycle transitions should not return 500.
- Repeated no-op actions should not write audit records.
- Final verification passes with `.artifacts\release-bin-slice33\`: Release build succeeds with 0 warnings and full Release suite passes 353/353 tests.
