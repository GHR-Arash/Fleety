# Slice 19 Plan: Vehicle Activity Report Preview

## Overview

Add an on-page vehicle activity preview table to `/reports` using the same authorized query path as the vehicle activity CSV export. This turns Reports from an export-only page into a useful report workspace while keeping the scope narrow: no new database model, no new API endpoint, and no dashboard cards yet.

## Scope

- Add an authorized list/preview method to `VehicleActivityReportService`.
- Keep CSV export backed by the same normalized list query.
- Update `/reports` to load and render vehicle activity rows.
- Add Apply and Reset controls for vehicle group/date filters.
- Show loading, empty, and error states.
- Add focused application tests for the list method.
- Extend UI smoke tests with preview rows and report controls.
- Update docs and context.

## Out of Scope

- New public report API endpoints.
- New report repository queries.
- Charts, dashboard cards, or report drilldowns.
- Pagination.
- Scheduled reports.
- Role-specific report permissions.
- Route-point-derived in-window distance calculation.

## Architecture Decisions

- `VehicleActivityReportService` should expose `ListAsync(VehicleActivityReportRequest, CancellationToken)` and continue enforcing organization and vehicle-group authorization there.
- `ExportCsvAsync` should call `ListAsync` to avoid duplicating authorization, limit normalization, and repository query construction.
- The Blazor Reports page should call the application service directly, matching the existing `/trips` and `/live` page pattern.
- The preview should use the same filters and default limit as CSV export (`limit=500`) so visible rows and exported rows match.
- UI smoke tests should replace `IVehicleActivityReportRepository` with an in-memory repository for deterministic preview content.

## Task List

### Phase 1: Application Service

- [ ] Task 1: Add `ListAsync` to `VehicleActivityReportService`
- [ ] Task 2: Refactor CSV export to reuse `ListAsync`
- [ ] Task 3: Add application tests for preview query behavior

### Checkpoint: Application

- [ ] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj`
- [ ] Authorized list returns rows.
- [ ] Unauthorized requested group returns empty rows and does not query repository.
- [ ] CSV export still uses normalized query behavior.

### Phase 2: Reports UI

- [ ] Task 4: Render preview table on `/reports`
- [ ] Task 5: Add Apply/Reset behavior and states
- [ ] Task 6: Extend UI smoke tests with deterministic report preview data

### Checkpoint: UI

- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice19-e2e\`
- [ ] `/reports` renders preview rows for authenticated users.
- [ ] `/reports` renders Apply, Reset, and CSV export controls.
- [ ] Anonymous route protection remains covered.

### Phase 3: Documentation and Verification

- [ ] Task 7: Update docs and project memory
- [ ] Task 8: Run release build and full release test suite

### Checkpoint: Complete

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice19\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice19\`
- [ ] `context.md`, `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `docs/user-manual.md` reflect the report preview workflow.

## Detailed Tasks

## Task 1: Add report list method

**Description:** Add `ListAsync` to `VehicleActivityReportService` that accepts `VehicleActivityReportRequest`, applies current organization and vehicle-group authorization, normalizes the limit, and returns `VehicleActivityReportRow` records.

**Acceptance criteria:**
- [ ] Authorized requests call `IVehicleActivityReportRepository.ListAsync`.
- [ ] Unauthorized requested vehicle groups return an empty collection.
- [ ] Repository query includes current organization ID and current vehicle-group claims.
- [ ] Limit is clamped to the existing `1..1000` range.

**Verification:**
- [ ] Application tests cover authorized, unauthorized, and limit-normalization paths.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Application/Reports/VehicleActivityReportService.cs`
- `tests/Fleety.Application.Tests/Reports/VehicleActivityReportServiceTests.cs`

**Estimated scope:** Small

## Task 2: Refactor CSV export to reuse list method

**Description:** Change `ExportCsvAsync` to call `ListAsync` and build CSV from the returned rows.

**Acceptance criteria:**
- [ ] CSV export behavior remains unchanged for authorized rows.
- [ ] Unauthorized requested vehicle groups still produce header-only CSV.
- [ ] Existing CSV export tests continue to pass.

**Verification:**
- [ ] Application report service tests pass.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Application/Reports/VehicleActivityReportService.cs`
- `tests/Fleety.Application.Tests/Reports/VehicleActivityReportServiceTests.cs`

**Estimated scope:** Extra small

## Task 3: Add application tests for preview behavior

**Description:** Extend the report service test suite to cover the new list method directly, not only CSV export.

**Acceptance criteria:**
- [ ] Test confirms rows are returned for authorized requests.
- [ ] Test confirms unauthorized requested group returns empty rows without repository access.
- [ ] Test confirms vehicle-group claims pass through to repository.
- [ ] Test confirms limit normalization.

**Verification:**
- [ ] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj`

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `tests/Fleety.Application.Tests/Reports/VehicleActivityReportServiceTests.cs`

**Estimated scope:** Small

## Task 4: Render preview table on reports page

**Description:** Inject `VehicleActivityReportService` into `Reports.razor`, load preview rows on initialization, and render a compact table.

**Acceptance criteria:**
- [ ] Preview includes plate number, active driver, latest status, trip counts, distance, duration, route points, and last telemetry timestamp.
- [ ] Empty state is shown when no rows match.
- [ ] Preview rows use stable `@key` values.
- [ ] Existing CSV export link remains visible and uses the same filters.

**Verification:**
- [ ] UI smoke test confirms a seeded plate number and driver name render on `/reports`.

**Dependencies:** Tasks 1-3

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Reports.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 5: Add Apply and Reset behavior

**Description:** Add Apply and Reset buttons to `/reports`, keeping preview and export URL in sync with selected filters.

**Acceptance criteria:**
- [ ] Apply reloads preview rows.
- [ ] Reset clears group/date filters and reloads preview rows.
- [ ] Loading state disables buttons while preview rows are loading.
- [ ] Errors are displayed in the existing form error pattern.

**Verification:**
- [ ] UI smoke test confirms Apply and Reset controls render.
- [ ] E2E test project passes.

**Dependencies:** Task 4

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Reports.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 6: Extend UI smoke tests

**Description:** Add deterministic report repository data to UI tests and assert the preview table renders.

**Acceptance criteria:**
- [ ] Test host replaces `IVehicleActivityReportRepository`.
- [ ] `/reports` authenticated render includes seeded vehicle activity row.
- [ ] `/reports` includes Apply, Reset, and vehicle activity CSV controls.
- [ ] Anonymous `/reports` coverage remains in route data.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice19-e2e\`

**Dependencies:** Tasks 4-5

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 7: Update docs and project memory

**Description:** Record that `/reports` now has a vehicle activity preview table, not only CSV export.

**Acceptance criteria:**
- [ ] `context.md` notes the preview behavior.
- [ ] `docs/architecture-context.md` notes Reports page calls the application report service directly.
- [ ] `docs/next-iteration-context.md` records Slice 19 completion after implementation.
- [ ] `docs/user-manual.md` describes the preview table and export.
- [ ] `tasks/slice-19-todo.md` is checked off as implementation progresses.

**Verification:**
- [ ] Docs distinguish report preview from report export.

**Dependencies:** Tasks 1-6

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-19-todo.md`

**Estimated scope:** Small

## Task 8: Run final verification

**Description:** Run the release build and full release test suite using a slice-specific artifact path.

**Acceptance criteria:**
- [ ] Release build succeeds with zero warnings.
- [ ] Full release test suite passes.
- [ ] Any skipped verification or blocked commit reason is documented in the final handoff.

**Verification:**
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice19\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice19\`

**Dependencies:** Tasks 1-7

**Files likely touched:**
- None expected beyond docs if verification reveals issues.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Preview and CSV export drift. | Medium | Make CSV export call the new `ListAsync` method. |
| UI test host starts using real infrastructure for report rows. | Medium | Register an in-memory `IVehicleActivityReportRepository` in UI tests. |
| Preview table becomes too wide on small screens. | Low | Reuse existing `table-wrap` and compact table patterns. |
| Distance semantics are misunderstood. | Medium | Keep docs noting current overlapping-trip full-distance behavior. |

## Open Questions

- Should future report preview rows link to vehicle detail or trip history filters?
- Should the preview support pagination after report volume grows?
- Should distance be route-point-derived within the selected window before dashboard cards are added?

## Parallelization Opportunities

- Application service tests and UI test fixture setup can be prepared independently once the `ListAsync` contract is defined.
- Documentation can be updated after the preview UI behavior is stable.
- Dashboard cards should remain a later slice after preview data is visible.
