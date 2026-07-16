# Slice 28 Plan: Map-Based Circle Geofence Drawing and Editing

## Overview

Add an interactive map editor to `/geofences` so users can create and edit circular geofences by placing the center on the map and adjusting the radius visually. This slice should reuse the existing circular geofence domain, service, persistence, APIs, and group assignment model. It should not introduce polygon geofence schema or processing changes.

## Scope

- Add a circular geofence editor map to the protected `/geofences` page.
- Let users click the map to set the geofence center.
- Let users adjust radius from the page controls and see the circle update on the map.
- Keep numeric latitude, longitude, and radius fields as the authoritative form values.
- When editing an existing geofence, center the editor map on that geofence and render its circle.
- Show existing circular geofences as context on the editor map.
- Keep create, update, activate/deactivate, and vehicle-group assignment behavior on the existing `GeofenceService` path.
- Add UI smoke coverage for the editor map markup and deterministic page state.
- Update docs and project memory after implementation.

## Out of Scope

- Polygon geofence domain, persistence, APIs, processing, or UI.
- Vertex drawing, vertex editing, polygon validation, or self-intersection detection.
- Direct vehicle-level geofence assignment.
- Geofence schedule rules.
- GPS-noise hysteresis or boundary debounce behavior.
- SignalR publishing for geofence events.
- New geofence backend APIs unless a narrow read-only DTO becomes necessary.
- Replacing numeric inputs; they remain available for precise entry and fallback.

## Architecture Decisions

- Keep this slice frontend-only plus tests/docs where possible. Existing circular geofence service contracts already support center/radius create and update.
- Introduce a separate `GeofenceEditorMap` Blazor component instead of reusing `LiveMap`, because the editor needs user input callbacks and form synchronization while `LiveMap` is read-only operational display.
- Use a collocated `GeofenceEditorMap.razor.js` module, following the existing `LiveMap` and `TripRouteMap` JS interop pattern.
- JS interop owns MapLibre initialization, source/layer updates, click handling, and disposal. Blazor owns form state and validation.
- Expose map clicks to Blazor through `DotNetObjectReference` and `[JSInvokable]` callback methods.
- Keep JS calls in `OnAfterRenderAsync`; use parameter flags to update map state after Blazor render.
- Render circles as approximate GeoJSON polygons using the same radius-in-meters approach as the live map overlay.
- Keep existing geofence list rows as the primary edit selector. Selecting a row's `Edit` button loads the form and updates the editor map.

## Follow-On Roadmap

- **Slice 29: Polygon geofence backend foundation**
  - Add polygon shape model, DTOs, persistence, migrations, API/service validation, and point-in-polygon processing.
- **Slice 30: Polygon geofence drawing/editing**
  - Add vertex draw/move/delete/close interactions and validation feedback in the geofence editor.
- **Slice 31: Geofence event realtime and alert integration**
  - Publish geofence events to live clients and start alert workflow integration.

## Task List

### Phase 1: Editor Map Component

- [ ] Task 1: Add `GeofenceEditorMap.razor` component contract
- [ ] Task 2: Add MapLibre initialization and circle rendering JS
- [ ] Task 3: Wire map click callbacks into Blazor form state

### Checkpoint: Component Foundation

- [ ] Web project builds.
- [ ] Map component follows the existing JS interop lifecycle.
- [ ] Map click can update latitude/longitude form state.
- [ ] Invalid or empty form values render a stable empty/editor state.

### Phase 2: Geofences Page Integration

- [ ] Task 4: Embed the editor map in `/geofences`
- [ ] Task 5: Synchronize numeric inputs, radius changes, and edit/reset flows
- [ ] Task 6: Render existing geofences as context on the editor map

### Checkpoint: User Workflow

- [ ] `/geofences` shows numeric fields and map editor together.
- [ ] Create flow can use map-selected center plus numeric radius.
- [ ] Edit flow loads the selected geofence into the map.
- [ ] Reset/cancel clears the active editor selection.
- [ ] Existing create/update/status/group assignment behavior remains unchanged.

### Phase 3: Tests, Docs, Verification

- [ ] Task 7: Extend UI smoke tests
- [ ] Task 8: Update user manual and project memory
- [ ] Task 9: Run final automated and runtime verification

### Checkpoint: Complete

- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice28-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice28\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice28\`
- [ ] Runtime check confirms signed-in `/geofences` returns `200` and editor map assets are served.
- [ ] Browser-level map interaction check is run if browser tooling is available; otherwise the final handoff states the limitation.

## Detailed Tasks

## Task 1: Add `GeofenceEditorMap.razor` component contract

**Description:** Create a dedicated geofence editor map component with typed parameters for the active draft geofence and contextual existing geofences.

**Acceptance criteria:**
- [ ] Component has stable `data-testid="geofence-editor-map"`.
- [ ] Parameters include center latitude, center longitude, radius meters, context geofences, and an event callback for map-selected center.
- [ ] Component owns a typed JS interop wrapper and implements `IAsyncDisposable`.
- [ ] JS module path and method names are constants like existing map components.

**Verification:**
- [ ] Web project builds.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor`

**Estimated scope:** Medium

## Task 2: Add MapLibre initialization and circle rendering JS

**Description:** Add a collocated JS module that initializes MapLibre, renders the draft circle, and renders existing geofences as lower-emphasis context.

**Acceptance criteria:**
- [ ] JS loads local MapLibre GL JS/CSS from `wwwroot/vendor/maplibre`.
- [ ] JS creates GeoJSON sources for draft geofence and context geofences.
- [ ] Draft circle has visually distinct fill/outline styling.
- [ ] Context geofences render below the draft circle.
- [ ] Circle coordinates use radius meters, not screen-pixel radius.
- [ ] Updating form values refreshes sources without reinitializing the map.

**Verification:**
- [ ] Web project builds.
- [ ] Static review confirms source updates are idempotent.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor.js`

**Estimated scope:** Medium

## Task 3: Wire map click callbacks into Blazor form state

**Description:** Let users click the editor map to set the circular geofence center.

**Acceptance criteria:**
- [ ] JS click handler sends longitude and latitude to Blazor.
- [ ] Blazor callback updates `form.CenterLatitude` and `form.CenterLongitude`.
- [ ] Map click does not mutate radius or group assignment state.
- [ ] Callback is disposed safely with the component.

**Verification:**
- [ ] Web project builds.

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor`
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor.js`

**Estimated scope:** Small

## Task 4: Embed the editor map in `/geofences`

**Description:** Add the editor map to the geofence management page near the create/edit form.

**Acceptance criteria:**
- [ ] `/geofences` renders the editor map for authenticated users.
- [ ] Existing numeric fields remain visible and usable.
- [ ] Page layout stays usable on desktop and mobile widths.
- [ ] Empty state prompts the user to choose a center without blocking numeric entry.

**Verification:**
- [ ] Authenticated UI smoke test finds `data-testid="geofence-editor-map"`.

**Dependencies:** Tasks 1-3

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`
- shared CSS if needed

**Estimated scope:** Medium

## Task 5: Synchronize numeric inputs, radius changes, and edit/reset flows

**Description:** Keep the map and numeric form in sync across create, edit, save, cancel, and reset flows.

**Acceptance criteria:**
- [ ] Changing latitude/longitude/radius numeric fields updates the draft circle.
- [ ] Clicking `Edit` on a geofence centers the draft circle on that geofence.
- [ ] Clicking `Cancel` or successful save clears the active draft state.
- [ ] Validation errors still use the existing `EditForm` validation path.

**Verification:**
- [ ] Focused E2E render test passes.

**Dependencies:** Task 4

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor`

**Estimated scope:** Medium

## Task 6: Render existing geofences as context on the editor map

**Description:** Show already configured circular geofences on the editor map so users can avoid accidental overlap.

**Acceptance criteria:**
- [ ] Context excludes archived geofences through existing service behavior.
- [ ] Active and inactive context geofences have distinguishable but restrained styling.
- [ ] The currently edited geofence is treated as the draft, not duplicated as context.
- [ ] Context rendering does not affect submitted create/update payloads.

**Verification:**
- [ ] Web project builds.

**Dependencies:** Task 5

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor`
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor.js`

**Estimated scope:** Small

## Task 7: Extend UI smoke tests

**Description:** Add deterministic server-render smoke coverage for the editor map and keep existing geofence management assertions.

**Acceptance criteria:**
- [ ] `GeofencesPage_RendersManagementForAuthenticatedUser` asserts editor map markup.
- [ ] Test data includes at least one active and one inactive geofence for context rendering.
- [ ] Existing assertions for numeric inputs, group checkboxes, list rows, and status actions remain.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice28-e2e\`

**Dependencies:** Tasks 4-6

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 8: Update user manual and project memory

**Description:** Record the new geofence editor workflow and clarify that polygon support is still deferred.

**Acceptance criteria:**
- [ ] `docs/user-manual.md` explains map click-to-set-center and numeric radius adjustment.
- [ ] `docs/architecture-context.md` records the dedicated geofence editor map component.
- [ ] `docs/next-iteration-context.md` records Slice 28 completion after implementation and points next focus to polygon backend foundation.
- [ ] `context.md` records current product and technical state.
- [ ] `tasks/slice-28-todo.md` is updated as implementation progresses.

**Verification:**
- [ ] Docs are internally consistent: circle drawing/editing is implemented, polygon drawing remains deferred.

**Dependencies:** Tasks 1-7

**Files likely touched:**
- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/slice-28-todo.md`

**Estimated scope:** Small

## Task 9: Run final automated and runtime verification

**Description:** Run focused E2E tests, Release build, full Release suite, and a runtime smoke check.

**Acceptance criteria:**
- [ ] Focused E2E suite passes.
- [ ] Release build succeeds with zero warnings.
- [ ] Full Release suite passes.
- [ ] Signed-in `/geofences` returns `200`.
- [ ] Editor map JS module is served.
- [ ] Browser interaction verification is completed if tooling is available; otherwise the final handoff states the limitation.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice28-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice28\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice28\`

**Dependencies:** Tasks 1-8

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Blazor form state and JS map state drift apart. | High | Keep numeric form values authoritative and treat map clicks as form updates. |
| Editor map duplicates live-map JS logic. | Medium | Copy only small circle/source helpers now; consider shared JS utility only after polygon work confirms reuse. |
| Map click callback leaks after component disposal. | Medium | Dispose `DotNetObjectReference` and JS module in `IAsyncDisposable`. |
| Runtime visual behavior is not covered by server-render tests. | Medium | Add deterministic markup tests plus runtime/browser verification when tooling is available. |
| Layout becomes too bulky on `/geofences`. | Medium | Keep map as an integrated form tool, not a nested card-heavy page redesign. |

## Open Questions

- Should clicking the context geofence list also focus that geofence on the editor map, or is the existing `Edit` action enough for this slice?
- Should the editor support dragging the center marker now, or keep click-to-set center only and defer drag handles until polygon drawing work?
- Should radius get a slider/stepper in addition to the numeric input, or is numeric radius sufficient for the first map editor slice?

## Parallelization Opportunities

- JS map rendering can proceed after the component contract is fixed.
- UI smoke test updates can proceed after the `data-testid` contract is chosen.
- Documentation can proceed after final labels and behavior are settled.
- Polygon backend work should remain sequential after this slice because it changes domain, persistence, APIs, and processing.
