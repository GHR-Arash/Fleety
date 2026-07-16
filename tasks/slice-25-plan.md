# Slice 25 Plan: Geofence Event History UI

## Overview

Add a protected Blazor page for browsing and exporting geofence entry/exit history. Slice 24 already exposed authorized JSON and CSV APIs, so this slice should focus on a usable operator workflow: filters, event table, empty/error states, CSV export, navigation, UI smoke coverage, and documentation.

## Scope

- Add protected `/geofence-events` Blazor page.
- Load event rows through `GeofenceEventHistoryService.ListAsync`.
- Load vehicle groups, vehicles, and geofences for filter options.
- Support filters for vehicle group, vehicle, geofence, event type, from date, and to date.
- Add Apply and Reset controls.
- Add CSV export link to `GET /api/geofence-events/export.csv` using the same selected filters.
- Render a compact event history table with vehicle, group, geofence, event type, timestamp, coordinates, and source telemetry.
- Add a primary navigation link.
- Add UI smoke tests for anonymous rejection and authenticated render.
- Update project docs, current context, and this slice todo state.

## Out of Scope

- New geofence event APIs or persistence changes.
- Event detail page.
- Live-map geofence rendering.
- Alert creation, acknowledgement, assignment, notes, or resolution workflows.
- SignalR publishing for geofence events.
- GPS-noise hysteresis or duplicate-boundary suppression improvements.
- Active schedule evaluation.
- Polygon geofences.
- Backfilling historical telemetry into geofence events.

## Architecture Decisions

- Keep authorization in the existing application service. The Blazor page should call `GeofenceEventHistoryService.ListAsync`, matching `/reports`, `/trips`, and `/live` page patterns.
- Keep CSV generation server-side through the existing `GET /api/geofence-events/export.csv` endpoint. The page only builds the export URL from selected filters.
- Use existing registry services for filter options:
  - `VehicleGroupService` for vehicle-group options.
  - `VehicleService` for vehicle options.
  - `GeofenceService` for geofence options.
- Use default `limit=100` for preview rows to match geofence event API defaults; CSV export should include `limit=500` so export is broader than the on-page preview but still bounded.
- Treat `eventType` as an option set with blank, `GeofenceEntered`, and `GeofenceExited`.
- Convert date inputs into inclusive UTC day bounds using the existing Reports page pattern: start of selected day and end of selected day.
- Use stable `data-testid` attributes for the page, filters, export link, and table.
- Keep the table text-focused for this slice; map rendering belongs to a later live-map geofence overlay slice.

## Task List

### Phase 1: Page Foundation

- [ ] Task 1: Add protected `/geofence-events` page shell
- [ ] Task 2: Load filter options and event preview rows
- [ ] Task 3: Add filter controls, Apply, Reset, states, and export URL

### Checkpoint: UI Foundation

- [ ] Authenticated `/geofence-events` render contains the page heading and filter controls.
- [ ] Anonymous `/geofence-events` request is rejected.
- [ ] CSV export link points to `/api/geofence-events/export.csv` with selected filters.

### Phase 2: Navigation and Tests

- [ ] Task 4: Add Geofence Events navigation link
- [ ] Task 5: Extend UI smoke tests with deterministic geofence event data

### Checkpoint: UI Coverage

- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice25-e2e\`
- [ ] `/geofence-events` renders event rows for authenticated users.
- [ ] Navigation includes `/geofence-events`.
- [ ] Existing `/reports`, `/trips`, and registry route smoke tests still pass.

### Phase 3: Documentation and Verification

- [ ] Task 6: Update docs and project memory
- [ ] Task 7: Run final verification

### Checkpoint: Complete

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice25\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice25\`
- [ ] `context.md`, `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `docs/user-manual.md` reflect the new `/geofence-events` workflow.

## Detailed Tasks

## Task 1: Add protected geofence events page shell

**Description:** Create a protected interactive Blazor page for geofence event history using the existing app shell and panel styling.

**Acceptance criteria:**
- [ ] `/geofence-events` is protected with `[Authorize]`.
- [ ] Page heading is `Geofence Events`.
- [ ] Page uses existing `app-shell`, `page-header`, and `panel` conventions.
- [ ] Initial empty/loading/error areas are present and readable.

**Verification:**
- [ ] Anonymous `/geofence-events` request returns unauthenticated/redirect behavior.
- [ ] Authenticated `/geofence-events` render contains `Geofence Events`.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/GeofenceEvents.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 2: Load filter options and event preview rows

**Description:** Inject the existing application services needed for filter options and event history, then load initial rows on page initialization.

**Acceptance criteria:**
- [ ] Vehicle-group options load from `VehicleGroupService.ListAsync`.
- [ ] Vehicle options load from `VehicleService.ListAsync`.
- [ ] Geofence options load from `GeofenceService.ListAsync`.
- [ ] Event rows load from `GeofenceEventHistoryService.ListAsync`.
- [ ] Initial preview uses `limit=100`.
- [ ] Errors are displayed through the existing form error pattern.

**Verification:**
- [ ] UI smoke test can render the page with in-memory repositories and deterministic event data.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/GeofenceEvents.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 3: Add filters, Apply, Reset, states, and export URL

**Description:** Add the user controls that turn the page into an event history browser.

**Acceptance criteria:**
- [ ] Filters include vehicle group, vehicle, geofence, event type, from date, and to date.
- [ ] Event type options include all events, entered, and exited.
- [ ] Apply reloads preview rows using selected filters.
- [ ] Reset clears filters and reloads preview rows.
- [ ] Loading state disables Apply and Reset.
- [ ] Empty state appears when no rows match.
- [ ] CSV export link includes selected filters and `limit=500`.
- [ ] Stable test ids exist for filters, table, and export link.

**Verification:**
- [ ] UI smoke test confirms filter controls and export URL render.
- [ ] UI smoke test confirms seeded event rows render.

**Dependencies:** Task 2

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/GeofenceEvents.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 4: Add Geofence Events navigation link

**Description:** Add a concise primary navigation link to the new page.

**Acceptance criteria:**
- [ ] Main navigation includes `href="/geofence-events"`.
- [ ] Link text is `Geofence Events`.
- [ ] Existing navigation links remain unchanged.

**Verification:**
- [ ] Authenticated UI smoke test confirms the nav link is present.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Layout/MainLayout.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Extra small

## Task 5: Extend UI smoke tests

**Description:** Add deterministic test coverage for the geofence event history UI.

**Acceptance criteria:**
- [ ] `/geofence-events` is included in anonymous rejection route data.
- [ ] `/geofence-events` is included in authenticated render route data.
- [ ] A geofence-event-specific test verifies heading, filters, table, event rows, export link, and nav link.
- [ ] Test services replace `IGeofenceEventHistoryRepository` and any option repositories needed by the page.
- [ ] Test rows include at least one entered event and one exited event where useful for display coverage.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice25-e2e\`

**Dependencies:** Tasks 1-4

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 6: Update docs and project memory

**Description:** Record the new geofence event history page and clarify what still remains deferred.

**Acceptance criteria:**
- [ ] `context.md` notes protected `/geofence-events` UI and CSV export action.
- [ ] `docs/architecture-context.md` records that the page calls `GeofenceEventHistoryService` directly and builds a CSV export URL.
- [ ] `docs/next-iteration-context.md` records Slice 25 completion after implementation and updates next focus.
- [ ] `docs/user-manual.md` explains how to use `/geofence-events`.
- [ ] `tasks/slice-25-todo.md` is checked off as work progresses.
- [ ] Docs still mark live-map geofence rendering, alerts, SignalR event publishing, GPS-noise hysteresis, active schedules, and polygon geofences as deferred.

**Verification:**
- [ ] Docs are internally consistent with the implemented page and existing API endpoints.

**Dependencies:** Tasks 1-5

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-25-todo.md`

**Estimated scope:** Small

## Task 7: Run final verification

**Description:** Run focused UI smoke tests, Release build, and full Release suite using slice-specific output paths.

**Acceptance criteria:**
- [ ] Focused E2E tests pass.
- [ ] Release build succeeds with zero warnings.
- [ ] Full Release test suite passes.
- [ ] Any skipped verification or blocked reason is documented in the final handoff.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice25-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice25\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice25\`

**Dependencies:** Tasks 1-6

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Page duplicates or weakens authorization behavior. | High | Call `GeofenceEventHistoryService.ListAsync` and keep CSV export in the existing authorized API endpoint. |
| Filter option lists expose unauthorized assets. | High | Use existing organization-scoped registry/geofence services; add UI test setup that mirrors authenticated organization context. |
| Preview and CSV export filters drift. | Medium | Build both the service request and CSV URL from the same selected filter fields. |
| Page becomes too wide on smaller screens. | Medium | Reuse `table-wrap` and compact data-table conventions; keep map rendering out of this slice. |
| UI tests require too much fixture setup. | Medium | Reuse the existing in-memory repository pattern from `RegistryPagesTests` and `GeofenceEventsEndpointTests`. |

## Open Questions

- Should the event table include active driver at event time later, or stay vehicle/geofence-focused?
- Should event rows link to `/live`, `/trips`, or future vehicle detail pages once those deep-link workflows exist?
- Should geofence management get a UI before live-map geofence rendering, or is API-only management acceptable for the next few slices?

## Parallelization Opportunities

- The page component and UI test repository fixture can be prepared together once DTO names are confirmed.
- Navigation and documentation can be handled independently after the route path is fixed.
- Live-map geofence rendering should remain a later slice because it uses a different MapLibre component path and asset behavior.
