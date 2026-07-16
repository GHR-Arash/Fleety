# Slice 29 Plan: Polygon Geofence Backend Foundation

## Overview

Add backend support for polygon geofences while preserving the existing circular geofence workflow. This slice should introduce polygon geometry in the domain, persistence, authenticated APIs, and telemetry entry/exit processing. It should not add polygon drawing/editing UI yet; the goal is to make polygon geofences a valid stored and processed shape that follow the same organization and vehicle-group authorization rules as circular geofences.

## Scope

- Add `Polygon` to supported geofence shape types.
- Add polygon vertex modeling and validation in the domain.
- Persist polygon vertices through EF Core and migrations.
- Preserve existing circle create/update/list/status API behavior.
- Add explicit polygon create/update API paths and application requests.
- Extend geofence DTOs to expose polygon vertices when present.
- Extend active geofence processing read models to include shape-specific geometry.
- Evaluate polygon geofences during accepted telemetry processing with point-in-polygon logic.
- Add tests for polygon validation, persistence projection, API authorization, and processing transitions.
- Update docs, project memory, and slice todo state.

## Out of Scope

- Polygon drawing/editing UI on `/geofences`.
- Polygon rendering on `/live`.
- Polygon rendering in `GeofenceEditorMap`.
- Import/export of polygon geometry as GeoJSON.
- Direct vehicle-level geofence assignment.
- Geofence schedules.
- GPS-noise hysteresis or boundary debouncing.
- SignalR geofence event publishing.
- Alert rule integration.
- Replacing the existing circle API contracts.

## Architecture Decisions

- Keep the existing `POST /api/geofences` and `PATCH /api/geofences/{id}` contracts as circular geofence operations for backward compatibility with the current UI and tests.
- Add explicit shape-specific API routes:
  - `POST /api/geofences/polygon`
  - `PATCH /api/geofences/{geofenceId}/polygon`
- Treat a polygon as an implicitly closed ring. Clients submit vertices once, without repeating the first vertex at the end.
- Store polygon vertices in a child table, `fleety.geofence_polygon_vertices`, instead of packing geometry into a JSON column. This keeps validation and projection simple in EF and avoids provider-specific JSON behavior.
- Make circle-specific columns nullable in `fleety.geofences` so polygon rows do not require fake center/radius values.
- Continue using `Geofence.ShapeType` as the discriminator for circle vs polygon.
- Keep vehicle-group assignment unchanged. A polygon geofence applies to vehicles in the assigned groups just like a circle.
- Use an application/domain point-in-polygon implementation for processing. Use the standard ray-casting rule, with boundary treated as inside to reduce edge-case event churn.
- Keep polygon self-intersection validation in the domain. Use latitude/longitude as planar coordinates for validation because polygon vertices are expected to be local operational zones, not continent-scale shapes.
- Defer map UI concerns. The backend will expose vertices through DTOs so a later UI slice can render and edit polygons without another contract change.

## Follow-On Roadmap

- **Slice 30: Polygon live-map rendering**
  - Render stored polygon geofences on `/live`, including labels and popups.
- **Slice 31: Map-based polygon drawing/editing**
  - Add vertex draw/move/delete/close interactions to `/geofences`.
- **Slice 32: Geofence event realtime and alert integration**
  - Publish geofence events to live clients and start alert workflow integration.

## Task List

### Phase 1: Domain Geometry

- [ ] Task 1: Add polygon shape type and vertex model
- [ ] Task 2: Add polygon creation/update validation
- [ ] Task 3: Add geometry containment helpers

### Checkpoint: Domain

- [ ] Domain tests cover circle compatibility.
- [ ] Domain tests cover valid polygon creation/update.
- [ ] Domain tests reject too few vertices, invalid coordinates, repeated vertices, and self-intersection.
- [ ] Boundary points are treated as inside.

### Phase 2: Persistence and Application Contracts

- [ ] Task 4: Add EF mapping and migration for polygon vertices
- [ ] Task 5: Extend DTOs and application service requests
- [ ] Task 6: Extend repositories and processing read models

### Checkpoint: Persistence/Application

- [ ] Existing circle API/service tests still pass.
- [ ] Polygon geofences round-trip through EF.
- [ ] DTOs expose polygon vertices in stable sequence order.
- [ ] Active processing queries return circle and polygon geometry.

### Phase 3: APIs and Processing

- [ ] Task 7: Add polygon API endpoints
- [ ] Task 8: Extend geofence processing for polygons
- [ ] Task 9: Add endpoint and processing tests

### Checkpoint: API/Processing

- [ ] Polygon create/update endpoints enforce organization-scoped vehicle groups.
- [ ] Accepted telemetry initializes polygon state without first-observation events.
- [ ] Later polygon enter/exit transitions emit the same event types as circles.
- [ ] Circle processing behavior is unchanged.

### Phase 4: Docs and Verification

- [ ] Task 10: Update docs and project memory
- [ ] Task 11: Run final verification

### Checkpoint: Complete

- [ ] `dotnet test tests/Fleety.Domain.Tests/Fleety.Domain.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice29-domain\`
- [ ] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice29-app\`
- [ ] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice29-infra\`
- [ ] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice29-processing\`
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice29-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice29\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice29\`

## Detailed Tasks

## Task 1: Add polygon shape type and vertex model

**Description:** Extend the domain model so a geofence can be either a circle or polygon, with polygon vertices represented as ordered domain-owned geometry.

**Acceptance criteria:**
- [ ] `GeofenceShapeTypes` supports `Polygon`.
- [ ] Domain has a polygon vertex type with sequence, latitude, and longitude.
- [ ] Circle geofences still set `ShapeType == Circle`.
- [ ] Polygon geofences set `ShapeType == Polygon` and expose ordered vertices.

**Verification:**
- [ ] Domain tests cover circle and polygon construction.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Domain/Geofences/Geofence.cs`
- `src/Fleety.Domain/Geofences/GeofenceShapeTypes.cs`
- `src/Fleety.Domain/Geofences/GeofencePolygonVertex.cs`
- `tests/Fleety.Domain.Tests/Geofences/GeofenceTests.cs`

**Estimated scope:** Medium

## Task 2: Add polygon creation/update validation

**Description:** Add domain methods for creating and updating polygon geofences, including vertex count and geometry validity checks.

**Acceptance criteria:**
- [ ] Polygon requires at least three distinct vertices.
- [ ] Each vertex latitude/longitude must be finite and in range.
- [ ] Consecutive duplicate vertices are rejected.
- [ ] Self-intersecting polygons are rejected.
- [ ] Updating a polygon replaces vertices in normalized sequence order.
- [ ] Circle update behavior remains unchanged.

**Verification:**
- [ ] Domain tests cover valid and invalid polygon updates.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Domain/Geofences/Geofence.cs`
- `tests/Fleety.Domain.Tests/Geofences/GeofenceTests.cs`

**Estimated scope:** Medium

## Task 3: Add geometry containment helpers

**Description:** Add reusable geometry logic for point-in-polygon and boundary detection so processing can evaluate polygon geofences deterministically.

**Acceptance criteria:**
- [ ] Point inside polygon returns true.
- [ ] Point outside polygon returns false.
- [ ] Point on edge or vertex returns true.
- [ ] Helper is independent from EF and web concerns.
- [ ] Circle distance behavior remains available for circular geofences.

**Verification:**
- [ ] Domain or processing unit tests cover inside, outside, edge, and vertex cases.

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `src/Fleety.Domain/Geofences/GeofenceGeometry.cs`
- `tests/Fleety.Domain.Tests/Geofences/GeofenceGeometryTests.cs`

**Estimated scope:** Small

## Task 4: Add EF mapping and migration for polygon vertices

**Description:** Persist polygon vertices and make circle-specific fields nullable for polygon rows.

**Acceptance criteria:**
- [ ] `FleetyDbContext` maps polygon vertices as a child collection.
- [ ] Migration adds `fleety.geofence_polygon_vertices`.
- [ ] Migration changes `CenterLatitude`, `CenterLongitude`, and `RadiusMeters` to nullable if the domain requires it.
- [ ] Existing circular geofence rows remain valid after migration.
- [ ] Model snapshot is updated.

**Verification:**
- [ ] Infrastructure tests or migration build verifies EF model compiles.

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/*AddPolygonGeofences*.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/FleetyDbContextModelSnapshot.cs`

**Estimated scope:** Medium

## Task 5: Extend DTOs and application service requests

**Description:** Add polygon-aware DTOs and application request types while preserving current circle request behavior.

**Acceptance criteria:**
- [ ] `GeofenceDto` includes optional ordered polygon vertices.
- [ ] Existing `CreateGeofenceRequest` and `UpdateGeofenceRequest` remain circle requests.
- [ ] New polygon create/update requests accept name, category, vertices, and vehicle group IDs.
- [ ] Application validation still rejects vehicle groups from other organizations.
- [ ] DTO mapping returns circle geometry for circles and polygon vertices for polygons.

**Verification:**
- [ ] Application tests cover polygon create/update and existing circle compatibility.

**Dependencies:** Tasks 1-4

**Files likely touched:**
- `src/Fleety.Application/Geofences/GeofenceDtos.cs`
- `src/Fleety.Application/Geofences/GeofenceService.cs`
- `tests/Fleety.Application.Tests/Geofences/GeofenceServiceTests.cs`

**Estimated scope:** Medium

## Task 6: Extend repositories and processing read models

**Description:** Include shape type and polygon geometry in active geofence processing queries.

**Acceptance criteria:**
- [ ] `ActiveGeofenceForProcessing` can represent circles and polygons.
- [ ] `GeofenceProcessingRepository.ListActiveForVehicleAsync` returns polygon vertices in sequence order.
- [ ] Circle records continue to include center/radius.
- [ ] Processing repository still filters by organization, active status, active vehicle, and assigned vehicle group.

**Verification:**
- [ ] Infrastructure tests cover active polygon projection and group scoping.

**Dependencies:** Tasks 4-5

**Files likely touched:**
- `src/Fleety.Application/Geofences/GeofenceProcessingDtos.cs`
- `src/Fleety.Infrastructure/Geofences/GeofenceProcessingRepository.cs`
- `tests/Fleety.Infrastructure.Tests/Geofences/GeofenceProcessingRepositoryTests.cs`

**Estimated scope:** Medium

## Task 7: Add polygon API endpoints

**Description:** Add authenticated polygon create/update endpoints without changing existing circle endpoint behavior.

**Acceptance criteria:**
- [ ] `POST /api/geofences/polygon` creates polygon geofences.
- [ ] `PATCH /api/geofences/{geofenceId}/polygon` updates polygon details and vertices.
- [ ] Both endpoints return `GeofenceDto`.
- [ ] Validation errors return `400`.
- [ ] Cross-organization geofences return `404`; cross-organization vehicle groups return `400`.
- [ ] Existing circle endpoint tests still pass unchanged.

**Verification:**
- [ ] E2E API tests cover polygon create/update and authorization failures.

**Dependencies:** Task 5

**Files likely touched:**
- `src/Fleety.Web/Api/GeofencesEndpoint.cs`
- `tests/Fleety.E2E.Tests/Api/GeofencesEndpointTests.cs`

**Estimated scope:** Small

## Task 8: Extend geofence processing for polygons

**Description:** Evaluate polygon geofences during accepted telemetry processing and emit the existing entered/exited events on state transitions.

**Acceptance criteria:**
- [ ] Circle geofences still use distance <= radius.
- [ ] Polygon geofences use point-in-polygon with boundary considered inside.
- [ ] First observation initializes state without an event for polygons.
- [ ] Later outside-to-inside and inside-to-outside polygon transitions create entered/exited events.
- [ ] Out-of-order telemetry does not mutate polygon state.

**Verification:**
- [ ] Processing tests cover polygon initial observation, enter, exit, and out-of-order behavior.

**Dependencies:** Tasks 3 and 6

**Files likely touched:**
- `src/Fleety.Processing/Geofences/GeofenceProcessor.cs`
- `tests/Fleety.Processing.Tests/Geofences/GeofenceProcessorTests.cs`

**Estimated scope:** Medium

## Task 9: Add endpoint and processing tests

**Description:** Fill the test coverage gaps created by the new geometry shape.

**Acceptance criteria:**
- [ ] Domain tests cover polygon validity rules.
- [ ] Application tests cover polygon request mapping and vehicle-group authorization.
- [ ] Infrastructure tests cover polygon persistence/projection.
- [ ] E2E tests cover polygon API JSON responses.
- [ ] Processing tests cover polygon enter/exit transitions.

**Verification:**
- [ ] Focused test projects pass.

**Dependencies:** Tasks 1-8

**Files likely touched:**
- `tests/Fleety.Domain.Tests/Geofences/*`
- `tests/Fleety.Application.Tests/Geofences/*`
- `tests/Fleety.Infrastructure.Tests/Geofences/*`
- `tests/Fleety.Processing.Tests/Geofences/*`
- `tests/Fleety.E2E.Tests/Api/GeofencesEndpointTests.cs`

**Estimated scope:** Medium

## Task 10: Update docs and project memory

**Description:** Record polygon backend support and clarify what UI work remains deferred.

**Acceptance criteria:**
- [ ] `context.md` records polygon backend foundation after implementation.
- [ ] `docs/architecture-context.md` records polygon storage and processing shape.
- [ ] `docs/next-iteration-context.md` records Slice 29 completion and next focus.
- [ ] `docs/user-manual.md` explains polygon API support if endpoints are user-visible.
- [ ] `tasks/slice-29-todo.md` is updated as work progresses.
- [ ] Docs still mark polygon drawing/editing UI and live polygon rendering as deferred.

**Verification:**
- [ ] Docs are internally consistent with backend-only polygon support.

**Dependencies:** Tasks 1-9

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-29-todo.md`

**Estimated scope:** Small

## Task 11: Run final verification

**Description:** Run focused tests, Release build, and full Release suite.

**Acceptance criteria:**
- [ ] Focused Domain, Application, Infrastructure, Processing, and E2E tests pass.
- [ ] Release build succeeds with zero warnings.
- [ ] Full Release suite passes.
- [ ] If a migration is added manually, EF migration metadata and snapshot are consistent.

**Verification:**
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice29\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice29\`

**Dependencies:** Tasks 1-10

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Shape model breaks current circle UI/API. | High | Preserve existing circle request types and endpoints; add polygon-specific endpoints. |
| EF mapping for owned/child vertices becomes difficult with private collections. | Medium | Follow existing assignment child collection pattern and test EF round-trip directly. |
| Point-in-polygon edge behavior causes event churn. | Medium | Treat boundary as inside for this slice; defer hysteresis/debounce to a later slice. |
| Self-intersection validation is geometrically imperfect on lat/lon. | Medium | Use planar validation for local operational zones and document that large/geodesic polygons are not supported yet. |
| Migration generation may be blocked by NuGet signature metadata/network issues. | Medium | Prefer `scripts/ef.ps1 migrations add`; if blocked, add migration files manually as previous geofence slices did and verify model snapshot/build. |
| Polygon support creates UI confusion because `/geofences` cannot draw polygons yet. | Low | Keep polygon endpoints API-only for this slice and document polygon UI as deferred. |

## Open Questions

- Should polygon update be allowed to change an existing circle geofence into a polygon, or should shape changes require create-new/archive-old? Recommended for Slice 29: allow shape-specific update to replace geometry and set `ShapeType`.
- Should polygons have a maximum vertex count now? Recommended for Slice 29: enforce a conservative limit such as 100 vertices to protect processing and map rendering.
- Should polygon APIs accept GeoJSON in addition to simple vertex arrays? Recommended for Slice 29: simple vertex arrays only; defer GeoJSON import/export.

## Parallelization Opportunities

- Domain geometry tests can be implemented before EF/API work.
- API tests can be drafted after request/DTO names are settled.
- Documentation can proceed after endpoint names and DTO shapes are final.
- Polygon UI work must wait until the DTO and persistence shape are implemented.
