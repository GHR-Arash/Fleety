# Slice 16 Todo: Vehicle Activity Report Correctness

## Task 1: Add Relational Repository Test Harness

**Description:** Add direct infrastructure test support for `VehicleActivityReportRepository`.

**Acceptance criteria:**

- [x] Infrastructure tests can create an isolated relational `FleetyDbContext`.
- [x] Tests can seed vehicles, drivers, assignments, latest states, and trips.
- [x] The real `VehicleActivityReportRepository` is exercised, not an in-memory fake.

**Verification:**

- [x] `dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --no-restore`

**Dependencies:** None.

**Files likely touched:**

- `tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj`
- `tests/Fleety.Infrastructure.Tests/Reports/VehicleActivityReportRepositoryTests.cs`

**Estimated scope:** Medium.

## Task 2: Cover Vehicle Row Projection

**Description:** Add repository tests for base vehicle rows and joined latest state/driver data.

**Acceptance criteria:**

- [x] Active vehicles with no trips appear in the report.
- [x] Archived vehicles are excluded.
- [x] Latest status, last telemetry timestamp, and last received timestamp are projected.
- [x] Active driver is projected.
- [x] Ended driver assignments are ignored.

**Verification:**

- [x] Focused infrastructure tests pass.

**Dependencies:** Task 1.

**Files likely touched:**

- `tests/Fleety.Infrastructure.Tests/Reports/VehicleActivityReportRepositoryTests.cs`

**Estimated scope:** Medium.

## Task 3: Cover Authorization and Filtering

**Description:** Add repository tests for organization and vehicle-group filtering.

**Acceptance criteria:**

- [x] Requested `vehicleGroupId` filters rows.
- [x] Claimed vehicle-group IDs narrow rows.
- [x] Vehicles and trips from other organizations are excluded.
- [x] `limit` bounds the number of vehicle rows.

**Verification:**

- [x] Focused infrastructure tests pass.

**Dependencies:** Task 1.

**Files likely touched:**

- `tests/Fleety.Infrastructure.Tests/Reports/VehicleActivityReportRepositoryTests.cs`

**Estimated scope:** Medium.

## Task 4: Cover Period Aggregate Semantics

**Description:** Add repository tests for trip aggregation and partial date-window behavior.

**Acceptance criteria:**

- [x] Trips fully inside the window are counted.
- [x] Trips overlapping the start/end of the window are counted.
- [x] Trips outside the window are excluded.
- [x] `DurationSeconds` is clipped to the requested period.
- [x] `DistanceMeters` semantics for partial overlaps are explicitly asserted.
- [x] `TripCount`, `CompletedTripCount`, `ActiveTripCount`, and `RoutePointCount` are asserted.

**Verification:**

- [x] Focused infrastructure tests pass.

**Dependencies:** Task 1.

**Files likely touched:**

- `tests/Fleety.Infrastructure.Tests/Reports/VehicleActivityReportRepositoryTests.cs`
- `src/Fleety.Infrastructure/Reports/VehicleActivityReportRepository.cs` if semantics are changed

**Estimated scope:** Medium.

## Task 5: Update Report Semantics Documentation

**Description:** Update docs and task records with the corrected coverage and explicit vehicle activity aggregate semantics.

**Acceptance criteria:**

- [x] `docs/user-manual.md` describes vehicle activity distance and duration semantics.
- [x] `docs/architecture-context.md` records the repository test coverage or semantic decision if relevant.
- [x] `context.md` records Slice 16 as completed.
- [x] `docs/next-iteration-context.md` identifies trip recalculation/audit behavior as next target.
- [x] `tasks/slice-15-todo.md` no longer overstates repository coverage if changed.
- [x] This todo records final verification results.

**Verification:**

- [x] `rg -n "Slice 16|VehicleActivityReportRepository|vehicle activity" context.md docs tasks src tests`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice16\`
- [x] `dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice16\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice16\`

**Verification results:**

- [x] Debug infrastructure tests pass: 25/25.
- [x] Release build passes with 0 warnings and 0 errors.
- [x] Release infrastructure tests pass: 25/25.
- [x] Full Release suite passes: 235/235.

**Dependencies:** Tasks 1-4.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-15-todo.md`
- `tasks/slice-16-todo.md`

**Estimated scope:** Small.

## Checkpoint: Vehicle Activity Report Correctness Ready

- [x] Real repository query has direct test coverage.
- [x] Period aggregate semantics are explicit and tested.
- [x] Build and full test suite pass.
- [x] Next slice can address trip recalculation/audit behavior.
