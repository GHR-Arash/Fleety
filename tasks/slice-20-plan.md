# Slice 20 Plan: Historical Activity Dashboard Cards

## Overview

Add lightweight dashboard cards to `/reports` above the vehicle activity preview table. The cards should summarize the currently loaded, authorized report preview rows: vehicles shown, active trips, completed trips, total distance, and total duration. This delivers the first historical activity dashboard experience without introducing new database queries, APIs, or persistence.

## Scope

- Compute dashboard card values from the current `/reports` preview rows.
- Render summary cards above the vehicle activity table.
- Keep Apply/Reset behavior synchronized across cards, preview rows, and CSV export filters.
- Add UI smoke assertions for seeded totals.
- Update docs and project memory.

## Out of Scope

- New public dashboard APIs.
- New report repository queries or database projections.
- Charts or time-series visualizations.
- Drilldowns from cards to filtered trip lists.
- Pagination.
- Route-point-derived in-window distance correction.
- Role-specific report permissions.

## Architecture Decisions

- Keep the slice in `Fleety.Web`: cards are presentation summaries over `VehicleActivityReportRow` data already authorized by `VehicleActivityReportService`.
- Do not add an application DTO unless the card calculations become reused outside the Reports page.
- Reuse the existing `live-summary`/summary-card styling pattern where reasonable, while keeping the reports page dense and operational.
- Use stable `data-testid` attributes for cards and values so UI smoke coverage can assert exact totals.
- Keep formatting consistent with the preview table: distance in meters/kilometers and duration in minutes/hours.

## Task List

### Phase 1: Card Calculations

- [ ] Task 1: Add report summary calculation helpers
- [ ] Task 2: Render dashboard cards on `/reports`

### Checkpoint: UI Foundation

- [ ] Cards render when report rows are loaded.
- [ ] Cards render zero/default values for empty results.
- [ ] Existing preview table remains unchanged.

### Phase 2: Tests

- [ ] Task 3: Extend UI smoke test data for deterministic totals
- [ ] Task 4: Add UI assertions for summary cards

### Checkpoint: UI Coverage

- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice20-e2e\`
- [ ] `/reports` shows expected vehicle count, active trips, completed trips, total distance, and total duration.
- [ ] Apply/Reset/export controls still render.

### Phase 3: Documentation and Verification

- [ ] Task 5: Update docs and project memory
- [ ] Task 6: Run release build and full release test suite

### Checkpoint: Complete

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice20\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice20\`
- [ ] `context.md`, `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `docs/user-manual.md` reflect the dashboard-card workflow.

## Detailed Tasks

## Task 1: Add report summary calculation helpers

**Description:** Add private computed properties or helper methods in `Reports.razor` to summarize the currently loaded `VehicleActivityReportRow` list.

**Acceptance criteria:**
- [ ] Vehicle count is `rows.Count`.
- [ ] Active trips total sums `ActiveTripCount`.
- [ ] Completed trips total sums `CompletedTripCount`.
- [ ] Total distance sums `DistanceMeters`.
- [ ] Total duration sums `DurationSeconds`.
- [ ] Formatting matches existing distance/duration formatters.

**Verification:**
- [ ] Focused UI smoke tests assert seeded totals.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Reports.razor`

**Estimated scope:** Small

## Task 2: Render dashboard cards

**Description:** Render a compact set of summary cards above the preview table and below the report action controls.

**Acceptance criteria:**
- [ ] Cards appear only within the Reports page.
- [ ] Cards use stable labels: `Vehicles shown`, `Active trips`, `Completed trips`, `Total distance`, `Total duration`.
- [ ] Cards have stable `data-testid` hooks.
- [ ] Cards fit the existing page layout on desktop and mobile.

**Verification:**
- [ ] Authenticated `/reports` render contains all card labels.
- [ ] Existing E2E UI route smoke tests pass.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Reports.razor`
- `src/Fleety.Web/wwwroot/app.css`

**Estimated scope:** Small

## Task 3: Extend UI smoke test data

**Description:** Adjust the in-memory vehicle activity report rows in `RegistryPagesTests` so summary totals are deterministic and easy to assert.

**Acceptance criteria:**
- [ ] Test data includes enough rows to prove aggregation, not just single-row rendering.
- [ ] Totals are simple and stable.
- [ ] Existing preview-row assertions remain meaningful.

**Verification:**
- [ ] UI smoke test compiles and fails before card assertions pass.

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 4: Add UI assertions for summary cards

**Description:** Extend the Reports page smoke test to assert summary card labels and values.

**Acceptance criteria:**
- [ ] Test asserts vehicle count.
- [ ] Test asserts active trip total.
- [ ] Test asserts completed trip total.
- [ ] Test asserts formatted total distance.
- [ ] Test asserts formatted total duration.
- [ ] Test still asserts preview table and CSV export link.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice20-e2e\`

**Dependencies:** Task 3

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 5: Update docs and project memory

**Description:** Record that `/reports` now includes dashboard cards over the current vehicle activity preview.

**Acceptance criteria:**
- [ ] `context.md` notes report dashboard cards.
- [ ] `docs/architecture-context.md` notes the cards are computed in the Reports UI from authorized preview rows.
- [ ] `docs/next-iteration-context.md` records Slice 20 completion after implementation.
- [ ] `docs/user-manual.md` describes the summary cards.
- [ ] `tasks/slice-20-todo.md` is checked off as implementation progresses.

**Verification:**
- [ ] Docs do not imply new APIs or persistence were added.

**Dependencies:** Tasks 1-4

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-20-todo.md`

**Estimated scope:** Small

## Task 6: Run final verification

**Description:** Run the release build and full release test suite using a slice-specific artifact path.

**Acceptance criteria:**
- [ ] Release build succeeds with zero warnings.
- [ ] Full release test suite passes.
- [ ] Any skipped verification or blocked commit reason is documented in the final handoff.

**Verification:**
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice20\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice20\`

**Dependencies:** Tasks 1-5

**Files likely touched:**
- None expected beyond docs if verification reveals issues.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Card totals are mistaken for full-dataset totals beyond the preview limit. | Medium | Use the label `Vehicles shown` and document that cards summarize the current preview rows. |
| UI becomes cluttered above the table. | Low | Keep cards compact and reuse existing summary-grid styling. |
| Totals drift from preview rows after filters change. | Medium | Compute cards directly from the same `rows` list loaded by Apply/Reset. |
| Distance semantics are still full-distance for overlapping trips. | Medium | Keep existing documentation note until route-point-derived in-window distance is implemented. |

## Open Questions

- Should future dashboard cards be backed by dedicated aggregate queries instead of preview-row totals?
- Should cards link into trip history filters once reports and trip filters share URL state?
- Should distance semantics be corrected before adding more distance-based dashboard views?

## Parallelization Opportunities

- UI card markup and test assertions can be developed together after test ids are named.
- Documentation can be updated after card labels and semantics are stable.
- Dedicated aggregate query design should remain a later slice.
