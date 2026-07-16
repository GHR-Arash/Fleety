# Slice 29 Todo: Polygon Geofence Backend Foundation

## Phase 1: Domain Geometry

- [x] Task 1: Add polygon shape type and vertex model
- [x] Task 2: Add polygon creation/update validation
- [x] Task 3: Add geometry containment helpers

## Phase 2: Persistence and Application Contracts

- [x] Task 4: Add EF mapping and migration for polygon vertices
- [x] Task 5: Extend DTOs and application service requests
- [x] Task 6: Extend repositories and processing read models

## Phase 3: APIs and Processing

- [x] Task 7: Add polygon API endpoints
- [x] Task 8: Extend geofence processing for polygons
- [x] Task 9: Add endpoint and processing tests

## Phase 4: Docs and Verification

- [x] Task 10: Update docs and project memory
- [x] Task 11: Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.Domain.Tests/Fleety.Domain.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice29-domain\`
- [x] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice29-app\`
- [x] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice29-infra\`
- [x] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice29-processing\`
- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice29-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice29\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice29\` timed out before reporting; Release test projects passed individually.

## Notes

- Existing circle endpoints and `/geofences` circle UI must keep working.
- Polygon support in this slice is backend/API/processing only.
- Polygon live-map rendering and polygon map drawing/editing are deferred to follow-on slices.
- Prefer generated EF migration through `scripts/ef.ps1`; add migration manually only if local EF tooling is blocked as in prior geofence slices.
- The solution-level Release test command timed out in this environment; each Release test project passed individually from `.artifacts\release-bin-slice29\`.
