# Slice 30 Plan: Polygon Geofence UI and Map Rendering

## Overview

Add user-facing polygon geofence workflows now that Slice 29 provides polygon domain, persistence, APIs, DTOs, and processing. This slice should let users create and edit polygon geofences from `/geofences`, draw vertices on the map editor, and render active polygon geofences on `/live`. It should preserve the current circular geofence workflow and avoid new database or processing changes.

## Scope

- Add shape selection to `/geofences` for circle vs polygon create/edit.
- Extend `GeofenceEditorMap` so it can render and edit polygon draft vertices.
- Let users add polygon vertices by clicking the editor map.
- Let users remove/reset polygon vertices and submit valid polygon geofences.
- Use existing `GeofenceService.CreatePolygonAsync` and `UpdatePolygonAsync` from the Blazor page.
- Render stored polygon geofences as context on the editor map.
- Render active polygon geofences on `/live` alongside circular overlays.
- Keep vehicle-group assignment behavior unchanged.
- Add UI smoke coverage for polygon controls and map state.
- Update docs and project memory.

## Out of Scope

- New EF migrations or persistence changes.
- New backend polygon processing rules.
- Direct vehicle-level geofence assignment.
- Polygon drag handles, vertex reorder controls, snapping, undo stacks, or GeoJSON import/export.
- Geofence schedule rules.
- GPS-noise hysteresis or boundary debounce behavior.
- SignalR publishing for geofence events.
- Alert rule integration.

## Architecture Decisions

- Keep `GeofenceService` as the UI integration point rather than calling HTTP APIs from Blazor.
- Model the form as one shape-aware geofence form with circle-specific center/radius fields and polygon-specific vertex fields.
- Keep circle numeric inputs authoritative for circle mode.
- In polygon mode, the map click appends vertices; the form shows an ordered vertex list for review/removal.
- Treat polygon rings as implicitly closed. The UI should not submit a repeated closing vertex.
- Use backend/domain validation as the final authority for invalid polygon geometry. The UI should provide basic count and coordinate feedback without duplicating all self-intersection rules.
- Extend existing map components instead of adding a second polygon-only map component.
- Use the existing `GeofenceDto.PolygonVertices` contract as the rendering source for editor context and live overlays.
- Preserve existing circle endpoint/service behavior and tests.

## Task List

### Phase 1: Shape-Aware Form State

- [ ] Task 1: Add shape mode and polygon form state to `/geofences`
- [ ] Task 2: Route save/edit flows through circle or polygon service methods
- [ ] Task 3: Add polygon vertex list controls

### Checkpoint: Form Foundation

- [ ] Circle create/edit still works.
- [ ] Polygon edit loads stored vertices in sequence order.
- [ ] Polygon save calls polygon service requests.
- [ ] Vehicle-group assignment remains required and unchanged.

### Phase 2: Polygon Editor Map

- [ ] Task 4: Extend `GeofenceEditorMap` contract for polygon drafts and context
- [ ] Task 5: Add polygon rendering to `GeofenceEditorMap.razor.js`
- [ ] Task 6: Wire map clicks to append polygon vertices in polygon mode

### Checkpoint: Editor Interaction

- [ ] Circle map click still sets circle center.
- [ ] Polygon map click appends a vertex.
- [ ] Draft polygon renders as points and an area when at least three vertices exist.
- [ ] Context renders both circle and polygon geofences.

### Phase 3: Live Map Rendering

- [ ] Task 7: Extend `LiveMap` geofence map state for polygons
- [ ] Task 8: Render polygon overlays, labels, and popups on `/live`

### Checkpoint: Live Map

- [ ] Circle overlays still render.
- [ ] Polygon overlays render from stored vertices.
- [ ] Vehicle group filter still narrows visible geofences.
- [ ] Geofence popup text works for circle and polygon shapes.

### Phase 4: Tests, Docs, Verification

- [ ] Task 9: Extend UI/API smoke coverage for polygon workflows
- [ ] Task 10: Update docs and project memory
- [ ] Task 11: Run final verification and runtime smoke checks

### Checkpoint: Complete

- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice30-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice30\`
- [ ] Release tests pass, preferably by solution wrapper; if the wrapper times out, run test projects individually and document it.
- [ ] Runtime smoke confirms signed-in `/geofences` and `/live` return `200` and map JS modules are served.

## Detailed Tasks

## Task 1: Add shape mode and polygon form state to `/geofences`

**Description:** Extend the geofence management page form so users can choose circle or polygon and the page can track polygon vertices.

**Acceptance criteria:**
- [ ] Form has a shape selector with Circle and Polygon.
- [ ] Circle mode shows center/radius controls.
- [ ] Polygon mode shows polygon vertex controls and hides circle-only radius requirements.
- [ ] Reset/cancel returns the form to circle mode with empty polygon vertices.

**Verification:**
- [ ] Web project builds.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`

**Estimated scope:** Medium

## Task 2: Route save/edit flows through circle or polygon service methods

**Description:** Make save and edit behavior shape-aware while preserving existing circular geofence behavior.

**Acceptance criteria:**
- [ ] Creating in circle mode calls `GeofenceService.CreateAsync`.
- [ ] Updating in circle mode calls `GeofenceService.UpdateAsync`.
- [ ] Creating in polygon mode calls `GeofenceService.CreatePolygonAsync`.
- [ ] Updating in polygon mode calls `GeofenceService.UpdatePolygonAsync`.
- [ ] Editing an existing polygon loads shape mode, name, category, group assignments, and vertices.

**Verification:**
- [ ] Focused E2E/API smoke tests pass.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`

**Estimated scope:** Medium

## Task 3: Add polygon vertex list controls

**Description:** Provide deterministic controls for reviewing and editing polygon vertices outside the map.

**Acceptance criteria:**
- [ ] Polygon mode lists vertices in order.
- [ ] Users can remove a vertex.
- [ ] Users can clear all vertices.
- [ ] UI shows a concise validation hint until at least three vertices exist.
- [ ] Submitted vertices use zero-based sequence order.

**Verification:**
- [ ] UI smoke test confirms polygon vertex controls render.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`

**Estimated scope:** Medium

## Task 4: Extend `GeofenceEditorMap` contract for polygon drafts and context

**Description:** Update the editor map component parameters and internal map state so it can represent circle and polygon draft shapes.

**Acceptance criteria:**
- [ ] Component accepts current shape mode.
- [ ] Component accepts polygon draft vertices.
- [ ] Component exposes a map coordinate callback usable for circle center selection or polygon vertex append.
- [ ] Context map state includes polygon geofences from `GeofenceDto.PolygonVertices`.

**Verification:**
- [ ] Web project builds.

**Dependencies:** Tasks 1-3

**Files likely touched:**
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor`
- `src/Fleety.Web/Components/Geofences/GeofenceMapCenterSelected.cs`

**Estimated scope:** Medium

## Task 5: Add polygon rendering to `GeofenceEditorMap.razor.js`

**Description:** Render draft and context polygons on the editor map using GeoJSON layers.

**Acceptance criteria:**
- [ ] Draft polygon vertices render as point markers.
- [ ] Draft polygon line renders with two vertices.
- [ ] Draft polygon fill renders when at least three vertices exist.
- [ ] Context polygon fill/outline/labels render without duplicating the edited polygon.
- [ ] Existing circle rendering remains unchanged.

**Verification:**
- [ ] Static review confirms source updates are idempotent.
- [ ] Web project builds.

**Dependencies:** Task 4

**Files likely touched:**
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor.js`

**Estimated scope:** Medium

## Task 6: Wire map clicks to append polygon vertices in polygon mode

**Description:** Connect editor map clicks to polygon vertex creation while preserving circle click-to-center behavior.

**Acceptance criteria:**
- [ ] Circle mode map clicks still update center latitude/longitude.
- [ ] Polygon mode map clicks append a vertex.
- [ ] Invalid click coordinates are ignored.
- [ ] The map updates immediately after each appended vertex.

**Verification:**
- [ ] Focused render/smoke test covers polygon mode markup; browser interaction check if available.

**Dependencies:** Tasks 4-5

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Geofences.razor`
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor`
- `src/Fleety.Web/Components/Geofences/GeofenceEditorMap.razor.js`

**Estimated scope:** Medium

## Task 7: Extend `LiveMap` geofence map state for polygons

**Description:** Include polygon geofence vertices in the live map state passed to JavaScript.

**Acceptance criteria:**
- [ ] `LiveMap` maps circle geofences with center/radius as before.
- [ ] `LiveMap` maps polygon geofences with ordered vertices.
- [ ] Invalid polygon DTOs are skipped defensively.
- [ ] Vehicle group filter behavior remains unchanged upstream.

**Verification:**
- [ ] Web project builds.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor`

**Estimated scope:** Small

## Task 8: Render polygon overlays, labels, and popups on `/live`

**Description:** Update the live map JavaScript to render polygon geofences alongside existing circular overlays.

**Acceptance criteria:**
- [ ] Polygon features render as fill and outline layers.
- [ ] Polygon labels appear near the polygon centroid or first valid vertex.
- [ ] Popups identify shape type, name, category, and group count.
- [ ] Circle popup behavior remains unchanged.
- [ ] Geofence layers remain below vehicles and trails.

**Verification:**
- [ ] Runtime smoke confirms `LiveMap.razor.js` is served.
- [ ] Browser visual check if tooling is available.

**Dependencies:** Task 7

**Files likely touched:**
- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor.js`

**Estimated scope:** Medium

## Task 9: Extend UI/API smoke coverage for polygon workflows

**Description:** Add deterministic automated coverage for polygon geofence UI visibility and shape-aware API/service behavior already exposed through E2E.

**Acceptance criteria:**
- [ ] Authenticated `/geofences` smoke test asserts shape selector and polygon controls.
- [ ] Existing geofence list smoke data includes at least one polygon geofence.
- [ ] `/live` smoke coverage includes polygon geofence DTO state where practical.
- [ ] Existing circle tests remain unchanged or are updated only for new shape-aware labels.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice30-e2e\`

**Dependencies:** Tasks 1-8

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`
- `tests/Fleety.E2E.Tests/Api/GeofencesEndpointTests.cs` if needed

**Estimated scope:** Medium

## Task 10: Update docs and project memory

**Description:** Record that polygon UI creation/editing and live-map rendering are now implemented.

**Acceptance criteria:**
- [ ] `docs/user-manual.md` explains polygon drawing workflow.
- [ ] `docs/architecture-context.md` records polygon editor/live rendering.
- [ ] `docs/next-iteration-context.md` records Slice 30 completion and next focus.
- [ ] `context.md` records current product and technical state.
- [ ] `tasks/slice-30-todo.md` is updated as work progresses.

**Verification:**
- [ ] Docs no longer describe polygon drawing/rendering as deferred after implementation.

**Dependencies:** Tasks 1-9

**Files likely touched:**
- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/slice-30-todo.md`

**Estimated scope:** Small

## Task 11: Run final verification and runtime smoke checks

**Description:** Run focused E2E, Release build/tests, and lightweight runtime checks for `/geofences` and `/live`.

**Acceptance criteria:**
- [ ] Focused E2E suite passes.
- [ ] Release build succeeds with zero warnings.
- [ ] Release tests pass by solution wrapper or individually with documented wrapper timeout.
- [ ] Signed-in `/geofences` returns `200`.
- [ ] Signed-in `/live` returns `200`.
- [ ] `GeofenceEditorMap.razor.js` and `LiveMap.razor.js` are served.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice30-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice30\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice30\`

**Dependencies:** Tasks 1-10

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Shape-aware form state regresses circle create/edit. | High | Keep circle request path intact and verify existing geofence page smoke tests. |
| JS map state becomes too complex. | Medium | Keep a single GeoJSON source per role where possible and use `featureType`/`shapeType` properties. |
| Polygon validation duplicated inconsistently in UI. | Medium | UI only checks basic count/coordinates; backend remains final authority for self-intersection and domain rules. |
| Live map labels for polygons are poorly placed. | Low | Use a simple centroid/average point fallback for this slice and improve later if needed. |
| Browser interactions are hard to verify in server-render tests. | Medium | Add deterministic markup/state tests plus runtime smoke; run browser visual checks when tooling is available. |

## Open Questions

- Should polygon mode allow manual latitude/longitude entry per vertex in this slice, or only map-click plus remove/clear? Recommended: map-click plus remove/clear now; manual entry can follow if needed.
- Should existing polygon geofences be editable in the same form immediately, or should the first UI slice create-only polygons? Recommended: support edit because backend update is already implemented.
- Should live-map polygon rendering ship in the same slice as drawing? Recommended: yes, because users need to see operational effect after creating polygons.

## Parallelization Opportunities

- Live-map polygon rendering can proceed after the `LiveMap` state contract is updated.
- Editor JS rendering can proceed after the Blazor map state contract is settled.
- Smoke tests can be drafted after stable `data-testid` values are chosen.
- Documentation can proceed after labels and workflow wording are final.
