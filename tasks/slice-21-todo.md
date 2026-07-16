# Slice 21 Todo: Route-Point-Derived In-Window Distance

## Phase 1: Contract and Tests

- [x] Task 1: Lock current aggregation contract and test data shape
- [x] Task 2: Add route-point-derived period distance tests

## Phase 2: Implementation

- [x] Task 3: Load route points for scoped overlapping trips
- [x] Task 4: Implement route-segment distance calculation and fallback
- [x] Task 5: Wire corrected distance into report rows

## Phase 3: Documentation and Verification

- [x] Task 6: Update docs and project memory
- [x] Task 7: Run final verification

## Verification Commands

- [x] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice21-infra\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice21\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice21\`

## Notes

- No public API shape change is planned.
- `/reports` dashboard cards and CSV export should inherit corrected `DistanceMeters` automatically.
- Boundary interpolation is intentionally deferred.
