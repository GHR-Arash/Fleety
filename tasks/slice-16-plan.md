# Slice 16 Plan: Vehicle Activity Report Correctness

## Overview

Harden the vehicle activity CSV implementation before moving to trip recalculation. Slice 15 added the report endpoint and application/service wiring, but review found the real EF repository is not directly tested and partial date-window distance semantics are ambiguous. This slice adds repository-level coverage for `VehicleActivityReportRepository`, makes period aggregate semantics explicit, and updates docs/task records so the report can be trusted as a baseline for future historical workflows.

## Architecture Decisions

- Keep this as a correctness slice: no new endpoint, UI page, or schema migration.
- Test `VehicleActivityReportRepository` directly against a relational EF provider so LINQ translation, joins, filters, and aggregate behavior are exercised.
- Prefer an in-memory SQLite relational test harness if package support is already available or can be added cleanly; otherwise use PostgreSQL-backed tests only if the repo already has a stable local test pattern.
- Define initial distance semantics explicitly as **full distance for trips overlapping the requested window**, while `DurationSeconds` is clipped to the requested period. A route-point-based in-window distance calculation is deferred until trip route reporting/recalculation work.
- Update labels/docs if needed so the report does not imply prorated distance for partial windows.

## Task List

### Task 1: Add Relational Repository Test Harness

- [ ] Decide the EF relational test provider for infrastructure repository tests.
- [ ] Add any required test package if not already available.
- [ ] Add helper creation for an isolated `FleetyDbContext`.
- [ ] Ensure the harness can seed vehicles, latest states, driver assignments, drivers, and trips.

### Task 2: Cover Vehicle Row Projection

- [ ] Add tests proving active vehicles appear even with no trips.
- [ ] Add tests proving archived vehicles are excluded.
- [ ] Add tests proving latest status, telemetry timestamp, and received timestamp are projected.
- [ ] Add tests proving active driver identity/name are projected and ended assignments are ignored.

### Checkpoint: Projection

- [ ] `dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --no-restore`
- [ ] Projection tests fail against broken joins/filters and pass against current intended behavior.

### Task 3: Cover Authorization and Filtering

- [ ] Add tests for requested `vehicleGroupId`.
- [ ] Add tests for claimed vehicle-group narrowing.
- [ ] Add tests proving another organization’s vehicles/trips are excluded.
- [ ] Add tests proving `limit` bounds the number of vehicle rows.

### Task 4: Cover Period Aggregate Semantics

- [ ] Add tests for trips fully inside the window.
- [ ] Add tests for trips overlapping the start/end of the window.
- [ ] Assert `TripCount`, `CompletedTripCount`, `ActiveTripCount`, `RoutePointCount`, and `DurationSeconds`.
- [ ] Decide and assert `DistanceMeters` behavior for partial overlaps.

### Checkpoint: Report Query

- [ ] Focused infrastructure tests pass.
- [ ] Application/E2E tests still pass after any semantic changes.

### Task 5: Update Report Semantics Documentation

- [ ] Update `docs/user-manual.md` to describe vehicle activity distance semantics.
- [ ] Update `docs/architecture-context.md` if repository/query semantics change.
- [ ] Update `context.md` with the correctness hardening result.
- [ ] Update `docs/next-iteration-context.md` with the next target.
- [ ] Update `tasks/slice-15-todo.md` if it currently overstates repository coverage.
- [ ] Record final Slice 16 verification in `tasks/slice-16-todo.md`.

### Final Checkpoint

- [ ] Release build passes.
- [ ] Focused infrastructure Release tests pass.
- [ ] Full Release suite passes.
- [ ] Vehicle activity repository has direct coverage for projection, authorization, filtering, and period aggregates.
- [ ] Next slice can address trip recalculation/audit behavior.

## Risks and Mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| SQLite behavior differs from PostgreSQL | Medium | Keep tests focused on LINQ/query semantics and avoid provider-specific SQL behavior. |
| Domain constructors make seeding hard | Medium | Use real domain constructors where possible; keep helper methods small and explicit. |
| Partial-window distance expectations are disputed | Medium | Document current full-overlapping-trip distance semantics and defer in-window route distance to a later slice. |
| Test package restore needs network access | Medium | First inspect available packages; if adding SQLite provider requires restore, request escalation only when needed. |

## Open Questions

- Should the report column be renamed from `DistanceMeters` to `OverlappingTripDistanceMeters` to make semantics explicit?
- Should route-point-derived in-window distance become part of trip recalculation/reporting work?
