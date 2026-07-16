# Slice 30 Todo: Polygon Geofence UI and Map Rendering

## Phase 1: Shape-Aware Form State

- [x] Task 1: Add shape mode and polygon form state to `/geofences`
- [x] Task 2: Route save/edit flows through circle or polygon service methods
- [x] Task 3: Add polygon vertex list controls

## Phase 2: Polygon Editor Map

- [x] Task 4: Extend `GeofenceEditorMap` contract for polygon drafts and context
- [x] Task 5: Add polygon rendering to `GeofenceEditorMap.razor.js`
- [x] Task 6: Wire map clicks to append polygon vertices in polygon mode

## Phase 3: Live Map Rendering

- [x] Task 7: Extend `LiveMap` geofence map state for polygons
- [x] Task 8: Render polygon overlays, labels, and popups on `/live`

## Phase 4: Tests, Docs, Verification

- [x] Task 9: Extend UI/API smoke coverage for polygon workflows
- [x] Task 10: Update docs and project memory
- [x] Task 11: Run final verification and runtime smoke checks

## Verification Commands

- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice30-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice30\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice30\`

## Notes

- This slice was frontend/UI and map rendering work only.
- Slice 29 already delivered polygon domain, persistence, APIs, DTOs, and processing.
- Circle geofence create/edit must remain working.
- Polygon rings are implicitly closed; do not submit a duplicate closing vertex.
- Backend validation remains the authority for invalid polygon geometry and self-intersection.
- Runtime smoke confirms signed-in `/geofences` and `/live` return `200`, and both map JS modules are served.
