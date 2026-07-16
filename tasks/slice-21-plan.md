# Slice 21 Plan: Route-Point-Derived In-Window Distance

## Overview

Correct vehicle activity report distance semantics so `DistanceMeters` reflects distance traveled inside the requested `from`/`to` window when stored trip route points can support that calculation. `/reports` preview rows, dashboard cards, and vehicle activity CSV export already reuse `VehicleActivityReportService`, so the corrected repository aggregate should flow through all report surfaces without new public APIs.

## Scope

- Update `VehicleActivityReportRepository` distance aggregation for trips overlapping a requested period.
- Calculate in-window distance from persisted `TripRoutePoint` segments ordered by sequence.
- Preserve current full-trip stored `DistanceMeters` behavior when no period filter is supplied.
- Preserve current full-trip stored `DistanceMeters` fallback for a period-overlapping trip when route points are too sparse to derive an in-window distance.
- Keep trip counts, active/completed counts, route point totals, duration clipping, authorization, limit behavior, and report UI shape unchanged.
- Update infrastructure tests, docs, project memory, and slice todo state.

## Out of Scope

- Recomputing or mutating stored `Trip.DistanceMeters`.
- Trip replay/mutation recalculation.
- Interpolating partial route segments at exact window boundaries.
- Changing `RoutePointCount` semantics.
- New report APIs, DTO fields, database schema, or UI controls.
- Dedicated aggregate queries for dashboard cards beyond the current preview rows.

## Distance Semantics

- A route segment is the distance between two consecutive route points for the same trip, ordered by `Sequence`.
- With no `from`/`to` filter, report distance remains the stored trip `DistanceMeters` sum.
- With a period filter, count route segments whose two endpoint timestamps are inside the requested period.
- If a trip overlaps the period but has fewer than two usable route points inside the period, use that trip's stored `DistanceMeters` as a compatibility fallback.
- Duration remains clipped to the period using current behavior.
- `RoutePointCount` continues to sum route points for overlapping trips rather than only in-window route points.

## Architecture Decisions

- Keep the calculation in `Fleety.Infrastructure.Reports.VehicleActivityReportRepository` because it is a read-model projection detail for the vehicle activity report.
- Continue loading scoped trip rows in memory after EF filtering to avoid expanding SQLite `DateTimeOffset` translation issues already worked around in this repository.
- Query only route points for scoped, overlapping trip IDs so unrelated route history is not loaded.
- Use the same haversine calculation shape as `Trip` distance accumulation to keep report-derived values aligned with stored trip distance.
- Do not expose a new application-level distance service unless the same route-segment calculation becomes needed by another read model.

## Task List

### Phase 1: Contract and Tests

- [ ] Task 1: Lock current aggregation contract and test data shape
- [ ] Task 2: Add route-point-derived period distance tests

### Checkpoint: Expected Behavior

- [ ] Tests prove full-trip distance remains unchanged without a period filter.
- [ ] Tests prove in-window route point segments replace full-trip distance when possible.
- [ ] Tests prove sparse in-window route data falls back to stored trip distance.

### Phase 2: Implementation

- [ ] Task 3: Load route points for scoped overlapping trips
- [ ] Task 4: Implement route-segment distance calculation and fallback
- [ ] Task 5: Wire corrected distance into report rows

### Checkpoint: Repository Correctness

- [ ] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice21-infra\`
- [ ] Existing organization, vehicle-group, latest-state, active-driver, limit, count, and duration tests still pass.

### Phase 3: Documentation and Verification

- [ ] Task 6: Update docs and project memory
- [ ] Task 7: Run release build and full release test suite

### Checkpoint: Complete

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice21\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice21\`
- [ ] `context.md`, `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `docs/user-manual.md` describe the corrected report distance behavior.

## Detailed Tasks

## Task 1: Lock current aggregation contract and test data shape

**Description:** Review `VehicleActivityReportRepository` and its relational tests to identify the smallest test helper changes needed for deterministic route-point distances.

**Acceptance criteria:**
- [ ] Existing overlap test expectations are updated only where distance semantics intentionally change.
- [ ] Test helpers can create trips with enough route points before, inside, and after a requested period.
- [ ] Existing count and duration assertions remain meaningful.

**Verification:**
- [ ] The modified tests fail against the current implementation for the intended distance assertions.

**Dependencies:** None

**Files likely touched:**
- `tests/Fleety.Infrastructure.Tests/Reports/VehicleActivityReportRepositoryTests.cs`

**Estimated scope:** Small

## Task 2: Add route-point-derived period distance tests

**Description:** Add focused repository coverage for in-window route distance behavior.

**Acceptance criteria:**
- [ ] A period-overlapping trip with route points before, inside, and after the period reports only in-window segment distance.
- [ ] A no-period query still reports stored full-trip distance.
- [ ] A period query with fewer than two in-window route points falls back to stored full-trip distance.
- [ ] Tests avoid brittle exact constants where haversine precision would make intent harder to read.

**Verification:**
- [ ] Focused infrastructure tests fail before implementation and pass after implementation.

**Dependencies:** Task 1

**Files likely touched:**
- `tests/Fleety.Infrastructure.Tests/Reports/VehicleActivityReportRepositoryTests.cs`

**Estimated scope:** Small

## Task 3: Load route points for scoped overlapping trips

**Description:** Extend the repository's trip aggregate source rows or adjacent lookup to include the route point data needed for period distance calculation.

**Acceptance criteria:**
- [ ] Route points are loaded only for trips selected by organization, scoped vehicle IDs, and overlap filters.
- [ ] Route points are ordered by trip and sequence before distance calculation.
- [ ] The query remains compatible with relational SQLite tests.
- [ ] No unrelated report consumers or DTOs change.

**Verification:**
- [ ] Existing repository tests still project active vehicles and trips correctly.

**Dependencies:** Task 2

**Files likely touched:**
- `src/Fleety.Infrastructure/Reports/VehicleActivityReportRepository.cs`

**Estimated scope:** Medium

## Task 4: Implement route-segment distance calculation and fallback

**Description:** Add private helpers to calculate distance from in-window consecutive route point segments and fall back to stored trip distance when route data cannot support the requested period.

**Acceptance criteria:**
- [ ] Segment distance uses route point latitude/longitude and the same earth-radius haversine approach as the `Trip` domain object.
- [ ] Both segment endpoints must be inside the requested period.
- [ ] `from`-only and `to`-only filters are handled.
- [ ] With no period filter, stored trip distance is returned directly.
- [ ] Sparse in-window route points do not produce a misleading zero for an overlapping trip.

**Verification:**
- [ ] Added period distance tests pass.

**Dependencies:** Task 3

**Files likely touched:**
- `src/Fleety.Infrastructure/Reports/VehicleActivityReportRepository.cs`

**Estimated scope:** Medium

## Task 5: Wire corrected distance into report rows

**Description:** Replace the current `trips.Sum(trip => trip.DistanceMeters)` aggregate with the corrected per-trip report distance.

**Acceptance criteria:**
- [ ] `VehicleActivityReportRow.DistanceMeters` reflects the corrected calculation.
- [ ] `/reports` summary cards and CSV export require no separate code change because they consume the same field.
- [ ] Route point count and duration calculations remain unchanged.

**Verification:**
- [ ] Infrastructure tests pass.
- [ ] Existing E2E report smoke tests pass without UI changes, unless seeded expected distance values need updates.

**Dependencies:** Task 4

**Files likely touched:**
- `src/Fleety.Infrastructure/Reports/VehicleActivityReportRepository.cs`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs` if seeded report expected totals change

**Estimated scope:** Small

## Task 6: Update docs and project memory

**Description:** Replace the deferred/full-trip distance caveat with the new route-point-derived behavior and fallback caveat.

**Acceptance criteria:**
- [ ] `context.md` states current vehicle activity distance behavior.
- [ ] `docs/architecture-context.md` states repository distance semantics and fallback.
- [ ] `docs/next-iteration-context.md` records Slice 21 completion after implementation and removes this item from the immediate next focus.
- [ ] `docs/user-manual.md` describes in-window distance and the sparse route-point fallback in user-facing terms.
- [ ] `tasks/slice-21-todo.md` is checked off as implementation progresses.

**Verification:**
- [ ] Docs do not imply interpolation or trip mutation was added.

**Dependencies:** Tasks 3-5

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-21-todo.md`

**Estimated scope:** Small

## Task 7: Run final verification

**Description:** Run focused infrastructure tests, then release build and full release test suite using slice-specific artifact paths.

**Acceptance criteria:**
- [ ] Focused infrastructure tests pass.
- [ ] Release build succeeds with zero warnings.
- [ ] Full release test suite passes.
- [ ] Any skipped verification or environment issue is documented in the final handoff.

**Verification:**
- [ ] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice21-infra\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice21\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice21\`

**Dependencies:** Tasks 1-6

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Boundary semantics are ambiguous. | Medium | Document that only segments with both endpoints inside the period are counted; interpolation remains out of scope. |
| Sparse route points overstate short reporting windows through fallback. | Medium | Keep the fallback explicit in docs and tests; revisit interpolation or zero-distance semantics later if product needs stricter reporting. |
| Loading route points for many trips becomes expensive. | Medium | Limit route point loading to already scoped overlapping trips and keep dedicated aggregate optimization for a later scale slice. |
| SQLite `DateTimeOffset` translation issues reappear. | Medium | Continue the repository's current pattern of applying some period logic in memory after scoped SQL reads. |
| E2E seeded report totals change unexpectedly. | Low | Update only assertions tied to corrected repository semantics; UI formatting should remain unchanged. |

## Open Questions

- Should future reporting interpolate partial first/last segments at period boundaries instead of requiring both endpoints inside the window?
- Should sparse in-window route data eventually return zero or a confidence indicator rather than falling back to full-trip distance?
- Should distance calculation become a shared domain/application utility if trip replay, reports, and route analytics all need it?

## Parallelization Opportunities

- Tests and repository implementation can be developed together once helper data shape is clear.
- Documentation can be updated after the exact fallback wording is verified by tests.
- E2E assertions only need review after repository tests define whether seeded totals changed.
