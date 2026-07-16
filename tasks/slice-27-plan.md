# Slice 27 Plan: Live Map Circular Geofence Rendering

## Overview

Render existing active circular geofences on the dispatcher live map. The current geofence model, management UI, event processing, and event history UI are circle-based, so this slice should make those configured geofence areas visible on `/live` before adding map drawing or polygon support.

## Scope

- Load authorized geofences for the live tracking page using existing `GeofenceService.ListAsync`.
- Filter rendered geofences to active circular geofences.
- Respect the current live vehicle-group filter by showing only geofences assigned to the selected group when a group filter is active.
- Pass geofence map data from `LiveTracking.razor` to `LiveMap.razor`.
- Add a show/hide geofences toggle on `/live`.
- Render circular geofence overlays in `LiveMap.razor.js` using MapLibre GeoJSON sources/layers.
- Render geofence labels and click popups with name, category, radius, and assigned groups where practical.
- Keep existing vehicle markers, selected vehicle highlighting, trail rendering, and SignalR marker updates working.
- Add UI smoke tests for geofence toggle/page state and deterministic geofence data.
- Update docs, project memory, and slice todo state.

## Out of Scope

- Map drawing/editing of geofences.
- Polygon geofence domain, persistence, APIs, processing, or UI.
- Geofence alert rules or alert workflow.
- SignalR geofence event publishing.
- GPS-noise hysteresis or boundary debouncing improvements.
- Active schedules.
- New geofence APIs unless a narrow read DTO becomes necessary.
- Direct vehicle-level geofence assignment.

## Architecture Decisions

- Use `GeofenceService.ListAsync` from the Blazor page instead of adding a live-map-specific API for this slice.
- Treat `GeofenceDto.ShapeType == Circle` and `Status == Active` as the renderable set.
- Keep authorization server-side through existing `GeofenceService` organization scoping and current identity context.
- Apply vehicle-group filter in the Blazor page before passing geofences to the map:
  - no selected group: show all active authorized geofences;
  - selected group: show active authorized geofences assigned to that group.
- Keep map rendering JS-only: `LiveMap.razor` converts DTOs into a serializable map state, and `LiveMap.razor.js` owns GeoJSON/layer updates.
- Use an approximate circular polygon in GeoJSON for each circle. This avoids adding a MapLibre plugin and keeps circles radius-true in meters rather than screen pixels.
- Add geofence layers below vehicle markers/trails so geofences provide context without obscuring vehicle state.
- Do not include geofences in automatic camera bounds initially; preserve current vehicle/selected/trail camera behavior.

## Follow-On Roadmap

- **Slice 28: Map-based circle drawing/editing**
  - Add a map panel to `/geofences`.
  - Let users click to set center and adjust radius.
  - Save through the existing circular geofence service.
- **Slice 29: Polygon geofence foundation**
  - Add polygon shape domain model, persistence, DTOs, APIs, and point-in-polygon processing.
  - Add tests for boundary and self-intersection/validity behavior.
- **Slice 30: Map-based polygon drawing/editing**
  - Add vertex drawing, moving, deletion, closing, and validation in the geofence UI.

## Task List

### Phase 1: Live Page State

- [ ] Task 1: Load active geofences in `/live`
- [ ] Task 2: Add show/hide geofences toggle and filtered map state
- [ ] Task 3: Pass geofence data into `LiveMap`

### Checkpoint: Blazor State

- [ ] Authenticated `/live` render includes the geofence toggle.
- [ ] Toggle default is on.
- [ ] Geofence map state is filtered by selected vehicle group.
- [ ] Existing live tracking page behavior remains intact.

### Phase 2: Map Rendering

- [ ] Task 4: Add geofence map records to `LiveMap.razor`
- [ ] Task 5: Render circle overlays and labels in `LiveMap.razor.js`
- [ ] Task 6: Add geofence popup/hover behavior

### Checkpoint: Map Behavior

- [ ] Map JS updates geofence source without reinitializing the map.
- [ ] Vehicle and trail sources still update as before.
- [ ] Geofence layers are below vehicle marker/label layers.
- [ ] No geofence overlay appears when the toggle is off.

### Phase 3: Tests, Docs, Verification

- [ ] Task 7: Extend UI smoke tests
- [ ] Task 8: Update docs and project memory
- [ ] Task 9: Run final verification and browser smoke check

### Checkpoint: Complete

- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice27-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice27\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice27\`
- [ ] Runtime/browser check confirms `/live` renders the map and the geofence layer can be toggled.

## Detailed Tasks

## Task 1: Load active geofences in `/live`

**Description:** Inject `GeofenceService` into the live tracking page, load geofences with existing services, and retain active circular geofences in page state.

**Acceptance criteria:**
- [ ] `LiveTracking.razor` injects `GeofenceService`.
- [ ] `LoadAsync` loads geofences alongside vehicle groups and live vehicles.
- [ ] Only active circular geofences are retained for live-map rendering.
- [ ] Load errors continue to use the existing `errorMessage` path.

**Verification:**
- [ ] Web project builds.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/LiveTracking.razor`

**Estimated scope:** Small

## Task 2: Add show/hide geofences toggle and filtered map state

**Description:** Add a compact control to `/live` so operators can show or hide geofence overlays.

**Acceptance criteria:**
- [ ] Toggle defaults to showing geofences.
- [ ] Toggle has stable `data-testid="live-geofences-toggle"`.
- [ ] When off, no geofences are passed to the map.
- [ ] When a vehicle-group filter is selected, only geofences assigned to that group are passed to the map.
- [ ] Existing search/status/group filters still behave as before.

**Verification:**
- [ ] UI smoke test confirms toggle markup renders.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/LiveTracking.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 3: Pass geofence data into `LiveMap`

**Description:** Extend the live map component contract with renderable geofences.

**Acceptance criteria:**
- [ ] `LiveMap.razor` has a `Geofences` parameter.
- [ ] `LiveTracking.razor` passes the filtered geofence collection.
- [ ] Existing map parameters remain unchanged.
- [ ] `OnParametersSet` still marks updates pending when geofences change.

**Verification:**
- [ ] Web project builds.

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/LiveTracking.razor`
- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor`

**Estimated scope:** Small

## Task 4: Add geofence map records to `LiveMap.razor`

**Description:** Convert geofence DTOs into serializable map state for JS interop.

**Acceptance criteria:**
- [ ] Map state includes geofence ID, name, category, center latitude/longitude, radius meters, and assigned group names or count.
- [ ] Invalid coordinates/radius are ignored defensively.
- [ ] Existing vehicle/trail map state serialization remains unchanged.

**Verification:**
- [ ] Web project builds.

**Dependencies:** Task 3

**Files likely touched:**
- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor`

**Estimated scope:** Small

## Task 5: Render circle overlays and labels in `LiveMap.razor.js`

**Description:** Add MapLibre source/layers for circular geofence overlays.

**Acceptance criteria:**
- [ ] JS adds `live-geofences` GeoJSON source.
- [ ] JS renders circle polygon fills and outlines.
- [ ] JS renders geofence labels.
- [ ] Geofence layers are added before vehicle marker/label layers.
- [ ] `update` refreshes geofence source data without map reinitialization.
- [ ] Circle polygons approximate radius in meters using center latitude/longitude and radius.

**Verification:**
- [ ] Runtime browser smoke can visually confirm overlays when geofences exist.

**Dependencies:** Task 4

**Files likely touched:**
- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor.js`

**Estimated scope:** Medium

## Task 6: Add geofence popup/hover behavior

**Description:** Add basic operator feedback for geofence overlays.

**Acceptance criteria:**
- [ ] Clicking a geofence opens a popup with name, category, radius, and assigned group information.
- [ ] Cursor changes over geofence fill/outline or label layers.
- [ ] Popup HTML is escaped like vehicle popups.
- [ ] Vehicle marker popup behavior still works.

**Verification:**
- [ ] Browser smoke confirms geofence click popup works.

**Dependencies:** Task 5

**Files likely touched:**
- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor.js`

**Estimated scope:** Small

## Task 7: Extend UI smoke tests

**Description:** Add deterministic smoke coverage for geofence rendering state on `/live`.

**Acceptance criteria:**
- [ ] Live tracking UI test provides at least one active geofence assigned to the live vehicle group.
- [ ] Test host registers in-memory `IGeofenceRepository`.
- [ ] `/live` authenticated render includes the geofence toggle.
- [ ] `/live` authenticated render includes stable map/test state indicating geofence overlay support.
- [ ] Existing registry route tests continue passing.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice27-e2e\`

**Dependencies:** Tasks 1-6

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 8: Update docs and project memory

**Description:** Record live-map geofence rendering and clarify remaining drawing/polygon scope.

**Acceptance criteria:**
- [ ] `context.md` notes live-map circular geofence rendering.
- [ ] `docs/architecture-context.md` records the `LiveMap` geofence overlay path.
- [ ] `docs/next-iteration-context.md` records Slice 27 completion after implementation and updates next focus to map drawing or polygon foundation.
- [ ] `docs/user-manual.md` explains the `/live` geofence toggle.
- [ ] `tasks/slice-27-todo.md` is checked off as work progresses.
- [ ] Docs still mark map drawing/editing, polygon geofences, alerts, SignalR geofence event publishing, schedules, and hysteresis as deferred.

**Verification:**
- [ ] Docs are internally consistent with implemented circle rendering only.

**Dependencies:** Tasks 1-7

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-27-todo.md`

**Estimated scope:** Small

## Task 9: Run final verification and browser smoke check

**Description:** Run focused tests, Release build, full Release suite, and a browser/runtime check for MapLibre rendering.

**Acceptance criteria:**
- [ ] Focused E2E tests pass.
- [ ] Release build succeeds with zero warnings.
- [ ] Full Release suite passes.
- [ ] Local runtime check confirms signed-in `/live` returns `200`.
- [ ] Browser-level check confirms geofence overlay rendering is nonblank and toggle works, or the final handoff clearly states why browser verification was not possible.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice27-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice27\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice27\`

**Dependencies:** Tasks 1-8

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Circle radius appears wrong because screen-pixel circles do not represent meters. | High | Render each circle as an approximate GeoJSON polygon computed from radius meters. |
| Geofence overlays obscure vehicle markers. | Medium | Add geofence fill/outline layers below vehicle and trail layers with low opacity. |
| Live updates reinitialize the map or reset camera. | High | Update only GeoJSON sources in JS; preserve existing initialization and camera behavior. |
| Large numbers of geofences hurt map performance. | Medium | Render only active authorized geofences and respect vehicle-group filter; defer clustering/simplification until measured. |
| UI tests cannot verify actual MapLibre pixels. | Medium | Add deterministic markup/state smoke tests and require a separate browser smoke check. |

## Open Questions

- Should live map show all active authorized geofences by default or only geofences matching visible vehicle groups?
- Should labels always show, or only at higher zoom levels?
- Should future map drawing reuse the live-map component or introduce a separate geofence editor map component?

## Parallelization Opportunities

- Blazor state/test work can proceed independently from JS layer rendering after the map state contract is defined.
- Docs can be updated after route labels and toggle text are final.
- Polygon foundation must remain separate because it changes domain, persistence, APIs, and processing semantics.
