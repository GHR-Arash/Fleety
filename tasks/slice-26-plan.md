# Slice 26 Plan: Geofence Management UI

## Overview

Add a protected Blazor page for creating and managing circular geofences and assigning them to vehicle groups. The backend geofence domain, persistence, service, and APIs already exist, so this slice should make geofence setup usable from the browser before live-map geofence rendering.

## Scope

- Add protected `/geofences` Blazor page.
- List non-archived geofences for the current organization.
- Create circular geofences with name, category, center latitude/longitude, radius meters, and one or more vehicle-group assignments.
- Edit geofence details and assigned vehicle groups.
- Activate/deactivate geofences through `GeofenceService.ChangeStatusAsync`.
- Load vehicle groups through `VehicleGroupService.ListAsync` for assignment controls.
- Add primary navigation link.
- Add UI smoke tests for anonymous rejection, authenticated render, and deterministic geofence rows/form controls.
- Update docs, current context, and this slice todo state.

## Out of Scope

- New geofence persistence or migrations.
- New geofence APIs.
- Direct vehicle-level geofence assignment.
- Polygon geofences.
- Map-based drawing/editing.
- Live-map geofence rendering.
- Geofence event history changes.
- Alerts, SignalR event publishing, active schedules, and GPS-noise hysteresis.
- Archive/delete workflow unless the existing application service grows explicit support in a later slice.

## Architecture Decisions

- Use `GeofenceService` directly from the Blazor page, matching the existing protected page pattern for asset registry, reports, trips, and geofence events.
- Keep geofence assignment group-based only. The form should present vehicle-group checkboxes and call create/update with `VehicleGroupIds`.
- Keep geometry entry numeric in this slice: latitude, longitude, and radius fields. Map drawing belongs to a later map-focused slice.
- Use the existing `GeofenceStatuses.Active` and `GeofenceStatuses.Inactive` status workflow; archived geofences are not listed by `GeofenceService.ListAsync`.
- Keep create and edit in one form, following registry page conventions.
- Show assigned group names in the list by resolving `GeofenceDto.VehicleGroupIds` against loaded `VehicleGroupDto` rows.
- Use stable `data-testid` values for page, form, group assignment controls, list rows, and status actions.

## Task List

### Phase 1: Page Foundation

- [ ] Task 1: Add protected `/geofences` page shell and nav link
- [ ] Task 2: Load geofences and vehicle groups
- [ ] Task 3: Render geofence list with assignment summaries and status actions

### Checkpoint: Read UI

- [ ] Authenticated `/geofences` render contains heading, form shell, and list region.
- [ ] Anonymous `/geofences` request is rejected.
- [ ] Existing geofences render with assigned group names and status.

### Phase 2: Manage Workflow

- [ ] Task 4: Add create/edit form with validation and group assignment checkboxes
- [ ] Task 5: Wire save, edit, cancel, activate, and deactivate behavior
- [ ] Task 6: Extend UI smoke tests with deterministic geofence data

### Checkpoint: Manage UI

- [ ] UI smoke test proves controls render for create/edit/status workflows.
- [ ] Page calls existing application services only; no new API or repository path is introduced.
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice26-e2e\`

### Phase 3: Documentation and Verification

- [ ] Task 7: Update docs and project memory
- [ ] Task 8: Run final verification

### Checkpoint: Complete

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice26\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice26\`
- [ ] `context.md`, `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `docs/user-manual.md` reflect the new `/geofences` workflow.

## Detailed Tasks

## Task 1: Add protected geofences page shell and nav link

**Description:** Create the new page and expose it from the main navigation.

**Acceptance criteria:**
- [ ] `/geofences` is protected with `[Authorize]`.
- [ ] Page heading is `Geofences`.
- [ ] Page uses existing `app-shell`, `page-header`, `registry-layout`, and `panel` conventions.
- [ ] Main navigation includes `href="/geofences"` with link text `Geofences`.

**Verification:**
- [ ] Anonymous `/geofences` request returns unauthenticated/redirect behavior.
- [ ] Authenticated `/geofences` render contains `Geofences`.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`
- `src/Fleety.Web/Components/Layout/MainLayout.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 2: Load geofences and vehicle groups

**Description:** Inject and call `GeofenceService` and `VehicleGroupService` so the page can render existing geofences and assignment choices.

**Acceptance criteria:**
- [ ] `VehicleGroupService.ListAsync` provides assignment options.
- [ ] `GeofenceService.ListAsync` provides current geofence rows.
- [ ] Loading, empty, and error states are rendered.
- [ ] The page handles an empty vehicle-group list by preventing save and showing a clear validation message.

**Verification:**
- [ ] UI smoke test can render the page with in-memory vehicle-group and geofence repositories.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 3: Render geofence list with assignment summaries and status actions

**Description:** Show non-archived geofences with useful operational details.

**Acceptance criteria:**
- [ ] List rows show name, category, status, center coordinates, radius, and assigned group names.
- [ ] Active and inactive rows are visually distinguishable through existing status-pill conventions.
- [ ] Each row has Edit and Activate/Deactivate actions as appropriate.
- [ ] Rows use stable `@key` values and test ids.

**Verification:**
- [ ] UI smoke test confirms seeded geofence name, category, radius, group name, and status render.

**Dependencies:** Task 2

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 4: Add create/edit form with validation and group assignment checkboxes

**Description:** Build the form used to create and update circular geofences.

**Acceptance criteria:**
- [ ] Form fields include name, category, latitude, longitude, radius meters, and vehicle-group assignments.
- [ ] Data annotations cover required name/category, latitude range `-90..90`, longitude range `-180..180`, radius minimum `1`, and at least one selected vehicle group.
- [ ] Edit action populates the form from the selected geofence.
- [ ] Cancel resets edit mode and clears form errors.
- [ ] Group assignment checkboxes preserve selected groups through validation failures.

**Verification:**
- [ ] UI smoke test confirms all form controls and group checkboxes render.

**Dependencies:** Tasks 2-3

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 5: Wire save, edit, cancel, activate, and deactivate behavior

**Description:** Connect the UI actions to the existing `GeofenceService` methods.

**Acceptance criteria:**
- [ ] Create calls `GeofenceService.CreateAsync`.
- [ ] Update calls `GeofenceService.UpdateAsync`.
- [ ] Activate/deactivate calls `GeofenceService.ChangeStatusAsync`.
- [ ] Failed application results display `result.Error.Message`.
- [ ] Successful actions reload geofence rows.
- [ ] Save/status buttons are disabled while work is in progress.

**Verification:**
- [ ] E2E UI smoke test exercises page render; service-level behavior remains covered by existing geofence API/application tests.
- [ ] Manual local check can create a geofence assigned to a group and see it in `/geofences` and `/geofence-events` filters.

**Dependencies:** Task 4

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 6: Extend UI smoke tests

**Description:** Add deterministic UI coverage for the new management page.

**Acceptance criteria:**
- [ ] `/geofences` is included in anonymous rejection route data.
- [ ] `/geofences` is included in authenticated render route data.
- [ ] A geofence-specific UI test verifies heading, nav link, form controls, group checkboxes, seeded geofence row, assigned groups, and status actions.
- [ ] Test host replaces `IGeofenceRepository` and `IVehicleGroupRepository` with in-memory fixtures.
- [ ] Existing route smoke tests continue to pass.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice26-e2e\`

**Dependencies:** Tasks 1-5

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 7: Update docs and project memory

**Description:** Record that geofences can now be managed and assigned to vehicle groups from the browser.

**Acceptance criteria:**
- [ ] `context.md` notes protected `/geofences` UI.
- [ ] `docs/architecture-context.md` records that the page calls `GeofenceService` and `VehicleGroupService` directly.
- [ ] `docs/next-iteration-context.md` records Slice 26 completion after implementation and updates next focus.
- [ ] `docs/user-manual.md` explains how to use `/geofences` and clarifies group-based assignment.
- [ ] `tasks/slice-26-todo.md` is checked off as work progresses.
- [ ] Docs still mark direct vehicle-level assignment, map drawing, live-map rendering, alerts, SignalR publishing, schedules, hysteresis, and polygon geofences as deferred.

**Verification:**
- [ ] Docs are internally consistent with the implemented page and existing API behavior.

**Dependencies:** Tasks 1-6

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-26-todo.md`

**Estimated scope:** Small

## Task 8: Run final verification

**Description:** Run focused E2E tests, Release build, and full Release suite with slice-specific output paths.

**Acceptance criteria:**
- [ ] Focused E2E tests pass.
- [ ] Release build succeeds with zero warnings.
- [ ] Full Release test suite passes.
- [ ] Any skipped verification or blocked reason is documented in the final handoff.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice26-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice26\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice26\`

**Dependencies:** Tasks 1-7

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Operators expect direct vehicle assignment. | Medium | Label the UI around vehicle groups and document that vehicles inherit geofences through group membership. |
| Numeric coordinate entry is error-prone. | Medium | Validate ranges and keep map drawing explicitly deferred to a later UX slice. |
| Empty group list makes geofence creation impossible. | Low | Show a clear empty assignment state and validation message requiring at least one vehicle group. |
| Page duplicates backend validation. | Low | Keep UI validation minimal and still display `GeofenceService` validation errors. |
| Status actions accidentally hide rows. | Low | Use only Active/Inactive in this slice; archive/delete remains out of scope. |

## Open Questions

- Should a later slice add map-click geofence drawing/editing, or is numeric entry enough for MVP setup?
- Should geofence management eventually include archive/delete, or should inactive be the only operator-facing removal path for now?
- Should live-map geofence rendering show all active authorized geofences or only geofences matching the current vehicle-group filter?

## Parallelization Opportunities

- UI page and UI test fixture can be built together once stable test ids are chosen.
- Documentation can be updated after route and field labels are final.
- Live-map geofence rendering remains a separate slice because it changes MapLibre JS behavior and needs browser-level verification.
