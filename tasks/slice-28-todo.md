# Slice 28 Todo: Map-Based Circle Geofence Drawing and Editing

## Phase 1: Editor Map Component

- [x] Task 1: Add `GeofenceEditorMap.razor` component contract
- [x] Task 2: Add MapLibre initialization and circle rendering JS
- [x] Task 3: Wire map click callbacks into Blazor form state

## Phase 2: Geofences Page Integration

- [x] Task 4: Embed the editor map in `/geofences`
- [x] Task 5: Synchronize numeric inputs, radius changes, and edit/reset flows
- [x] Task 6: Render existing geofences as context on the editor map

## Phase 3: Tests, Docs, Verification

- [x] Task 7: Extend UI smoke tests
- [x] Task 8: Update user manual and project memory
- [x] Task 9: Run final automated and runtime verification

## Verification Commands

- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice28-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice28\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice28\`

## Notes

- This slice improves circular geofence create/edit UX only.
- Numeric latitude, longitude, and radius fields remain the authoritative form inputs.
- Polygon geofence domain, persistence, processing, and drawing remain deferred to follow-on slices.
- Browser-level interaction verification should be run if browser tooling is available; otherwise document the limitation in the handoff.
- Runtime smoke confirms signed-in `/geofences` returns `200`, `data-testid="geofence-editor-map"` is present, and `GeofenceEditorMap.razor.js` is served.
