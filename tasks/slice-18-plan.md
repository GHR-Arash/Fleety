# Slice 18 Plan: Reports Entry Point

## Overview

Add the first dedicated reports UI entry point at `/reports`. The page should expose the existing vehicle activity CSV export with group/date filters, move the temporary vehicle activity export action out of `/trips`, and add navigation and smoke coverage. This slice does not add new report data queries; it packages the already-implemented report endpoint into a clearer user workflow and prepares space for future report/dashboard cards.

## Scope

- Add protected Blazor page `/reports`.
- Add Reports navigation link in the main layout.
- Expose vehicle activity CSV export controls on `/reports`.
- Reuse existing vehicle group filter data and existing `GET /api/reports/vehicle-activity.csv`.
- Remove the temporary vehicle activity export link from `/trips`.
- Add E2E UI smoke tests for anonymous rejection and authenticated render.
- Update project docs and current context.

## Out of Scope

- New report APIs or persistence queries.
- On-page report preview tables or charts.
- Dashboard metrics.
- Scheduled reports.
- Report permissions beyond current authenticated organization and vehicle-group authorization behavior.
- Route-point-derived in-window distance calculation.

## Architecture Decisions

- Keep report generation server-side through the existing authenticated API endpoint.
- Keep the Blazor page lightweight: it builds a URL to the report CSV endpoint instead of duplicating report data loading in the component.
- Use `VehicleGroupService.ListAsync` only for filter options; report authorization remains in `VehicleActivityReportService`.
- Move the vehicle activity export action from `/trips` to `/reports` so trips stays focused on trip history.
- Follow the existing protected page pattern used by `/trips`, `/live`, and registry pages.

## Task List

### Phase 1: UI Page Foundation

- [ ] Task 1: Add protected `/reports` page shell
- [ ] Task 2: Add vehicle activity export filters and URL builder
- [ ] Task 3: Add Reports navigation link

### Checkpoint: UI Foundation

- [ ] Reports page renders for authenticated users.
- [ ] Reports page rejects anonymous users.
- [ ] Vehicle activity CSV link includes expected default limit and filter query parameters.

### Phase 2: Cleanup and Tests

- [ ] Task 4: Remove temporary vehicle activity export action from `/trips`
- [ ] Task 5: Extend UI smoke tests for `/reports`

### Checkpoint: UI Coverage

- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice18-e2e\`
- [ ] Trips page still renders trip CSV export.
- [ ] Reports page renders vehicle activity export controls.
- [ ] Main navigation includes Reports.

### Phase 3: Documentation and Verification

- [ ] Task 6: Update docs and project memory
- [ ] Task 7: Run release build and full release test suite

### Checkpoint: Complete

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice18\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice18\`
- [ ] `context.md`, `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `docs/user-manual.md` reflect the new `/reports` workflow.

## Detailed Tasks

## Task 1: Add protected reports page shell

**Description:** Create `Reports.razor` under `src/Fleety.Web/Components/Pages` using the current protected interactive server page pattern.

**Acceptance criteria:**
- [ ] `/reports` is protected with `[Authorize]`.
- [ ] Page heading is `Reports`.
- [ ] Page uses existing app shell and panel styling.

**Verification:**
- [ ] Anonymous `/reports` request returns unauthenticated/redirect behavior.
- [ ] Authenticated `/reports` render contains `Reports`.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Reports.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 2: Add vehicle activity export filters and URL builder

**Description:** Add vehicle group, from date, and to date controls on `/reports`, then build a link to `/api/reports/vehicle-activity.csv`.

**Acceptance criteria:**
- [ ] Vehicle group options load from `VehicleGroupService.ListAsync`.
- [ ] Export URL includes `vehicleGroupId` only when selected.
- [ ] Export URL includes ISO-8601 `from`/`to` values when dates are selected.
- [ ] Export URL includes `limit=500`.
- [ ] Link has a stable test id, such as `reports-vehicle-activity-export-csv`.

**Verification:**
- [ ] UI smoke test confirms default export URL contains `/api/reports/vehicle-activity.csv?limit=500`.
- [ ] UI smoke test confirms the filter controls render.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Reports.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 3: Add Reports navigation link

**Description:** Add a Reports link to the primary navigation in `MainLayout.razor`.

**Acceptance criteria:**
- [ ] Main navigation includes a link to `/reports`.
- [ ] Link text is concise and consistent with existing nav labels.

**Verification:**
- [ ] Authenticated page render includes `href="/reports"`.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Layout/MainLayout.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Extra small

## Task 4: Remove temporary vehicle activity export action from trips

**Description:** Remove the vehicle activity CSV export link and URL builder from `Trips.razor`, leaving trip CSV export intact.

**Acceptance criteria:**
- [ ] `/trips` no longer renders `vehicle-activity-export-csv`.
- [ ] `/trips` still renders `trips-export-csv`.
- [ ] No dead `VehicleActivityExportUrl` code remains in `Trips.razor`.

**Verification:**
- [ ] Trips UI smoke test confirms trip export remains and vehicle activity export is absent.

**Dependencies:** Tasks 1-3

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Trips.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 5: Extend UI smoke tests

**Description:** Update existing UI smoke coverage to include `/reports` and report-specific assertions.

**Acceptance criteria:**
- [ ] `/reports` is included in anonymous rejection route data.
- [ ] `/reports` is included in authenticated render route data.
- [ ] A report-specific test verifies vehicle activity export controls and URL.
- [ ] Existing trips route-map test is updated for the moved export action.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice18-e2e\`

**Dependencies:** Tasks 1-4

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 6: Update docs and project memory

**Description:** Record the new reports page and the removal of the temporary trips export action.

**Acceptance criteria:**
- [ ] `context.md` notes `/reports` as the vehicle activity report entry point.
- [ ] `docs/architecture-context.md` notes the protected reports UI page.
- [ ] `docs/next-iteration-context.md` records Slice 18 completion after implementation.
- [ ] `docs/user-manual.md` explains how to use `/reports`.
- [ ] `tasks/slice-18-todo.md` is checked off as implementation progresses.

**Verification:**
- [ ] Docs no longer say vehicle activity export is accessed from `/trips`.

**Dependencies:** Tasks 1-5

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-18-todo.md`

**Estimated scope:** Small

## Task 7: Run final verification

**Description:** Run the release build and full release test suite using a slice-specific artifact path.

**Acceptance criteria:**
- [ ] Release build succeeds with zero warnings.
- [ ] Full release suite passes.
- [ ] Any skipped verification or blocked commit reason is documented in the final handoff.

**Verification:**
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice18\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice18\`

**Dependencies:** Tasks 1-6

**Files likely touched:**
- None expected beyond docs if verification reveals issues.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Reports page duplicates report authorization logic. | Medium | Only build the CSV URL; keep authorization in the existing API/service. |
| Moving the export link makes users lose discoverability. | Low | Add Reports nav link and document `/reports` as the report entry point. |
| UI tests become slow due existing web host startup cost. | Low | Use slice-specific `BaseOutputPath` for focused E2E runs to avoid stale output locks. |
| Date filters build unexpected timezone boundaries. | Medium | Match existing trip page behavior: start/end of selected date in UTC offset form. |

## Open Questions

- Should future reports pages show report previews before export, or remain export-first?
- Should Reports be visible to all signed-in users, or later restricted by role?
- Should vehicle activity distance semantics be improved before adding more report cards?

## Parallelization Opportunities

- The page and tests can be implemented together after the expected markup/test ids are decided.
- Documentation can be updated after the UI behavior is stable.
- Future report cards should be separate slices once their data contracts exist.
