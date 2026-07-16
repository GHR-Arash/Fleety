# Slice 22 Plan: Circular Geofence Foundation

## Overview

Add the first geofence management slice: persisted circular geofences assigned to vehicle groups, exposed through authenticated organization-scoped APIs. This establishes the domain, schema, service, repository, endpoint, and test foundation needed before later slices evaluate telemetry crossings, display geofences on the live map, store geofence events, and export event history.

## Scope

- Add a circular `Geofence` domain model with organization ownership, name, category, center coordinates, radius, assigned vehicle groups, status, and archive/deactivation behavior.
- Add strongly typed geofence IDs and status/shape constants following existing domain style.
- Add EF Core mapping, `DbSet`, migration, and repository implementation.
- Add application DTOs, create/update/status requests, repository interface, and `GeofenceService`.
- Expose authenticated `/api/geofences` list/create/detail/update/status endpoints.
- Enforce organization isolation and validate assigned vehicle groups belong to the current organization.
- Add E2E API tests with in-memory repositories and focused domain/infrastructure tests where useful.
- Update docs, project memory, and slice todo state.

## Out of Scope

- Geofence entry/exit detection.
- Geofence event storage and `/api/geofence-events`.
- Duplicate boundary suppression.
- Alert rules or alert creation.
- CSV export for geofence events.
- Live-map geofence rendering.
- Blazor geofence management UI.
- Polygon geofences.
- Active schedule evaluation beyond storing a nullable/reserved schedule field.

## Architecture Decisions

- Put geofence domain types under `Fleety.Domain.Geofences` to keep the next Phase 3 module separate from `Fleet`.
- Put application service/contracts under `Fleety.Application.Geofences` and infrastructure repository under `Fleety.Infrastructure.Geofences`.
- Model only circular geofences in this slice with `ShapeType = Circle`; polygon data remains absent, not nullable placeholder columns.
- Store vehicle-group assignments as a child table so future evaluation can query geofences by vehicle group.
- Use soft archive/inactive status instead of hard delete, matching vehicle/driver/device registry behavior.
- Keep status endpoint as `PATCH /api/geofences/{geofenceId}/status` to match the MVP API shape.
- Store `ActiveSchedule` as nullable JSON/text only if a compact persistence shape already fits cleanly; otherwise defer detailed schedules and keep status as the active/inactive control.
- Do not add audit logging unless the implementation can reuse existing audit patterns cleanly within the slice; if added, include create/update/status/archive actions and tests.

## API Shape

- `GET /api/geofences`
- `POST /api/geofences`
- `GET /api/geofences/{geofenceId}`
- `PATCH /api/geofences/{geofenceId}`
- `PATCH /api/geofences/{geofenceId}/status`

Initial create/update body:

```json
{
  "name": "Depot",
  "category": "Depot",
  "centerLatitude": 35.6892,
  "centerLongitude": 51.3890,
  "radiusMeters": 250,
  "vehicleGroupIds": ["..."]
}
```

Initial status body:

```json
{
  "status": "Inactive"
}
```

## Task List

### Phase 1: Domain and Contracts

- [ ] Task 1: Add geofence domain model and validation tests
- [ ] Task 2: Add application DTOs, requests, repository interface, and service

### Checkpoint: Domain/Application

- [ ] Domain tests pass.
- [ ] Application service tests or E2E service seams compile.
- [ ] Validation rules are explicit for name, coordinates, radius, status, and vehicle-group assignments.

### Phase 2: Persistence and APIs

- [ ] Task 3: Add EF mapping, migration, and infrastructure repository
- [ ] Task 4: Add geofence endpoint and DI registration
- [ ] Task 5: Add API tests for auth, isolation, validation, CRUD, and status changes

### Checkpoint: Usable API

- [ ] `GET /api/geofences` rejects unauthenticated requests.
- [ ] Authenticated users can create, list, fetch, update, and change geofence status in their organization.
- [ ] Cross-organization vehicle-group assignment and geofence access are rejected.
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice22-e2e\`

### Phase 3: Documentation and Verification

- [ ] Task 6: Update docs, project memory, and slice todo
- [ ] Task 7: Run migration-aware final verification

### Checkpoint: Complete

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice22\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice22\`
- [ ] `context.md`, `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `docs/user-manual.md` describe the geofence management APIs and deferred event/evaluation work.

## Detailed Tasks

## Task 1: Add geofence domain model and validation tests

**Description:** Add core geofence domain types and validation for circular geofence state.

**Acceptance criteria:**
- [ ] `Geofence` includes ID, organization ID, name, category, shape type, center latitude/longitude, radius meters, status, assigned vehicle group IDs, created/updated/archive timestamps as needed.
- [ ] Name is required and bounded.
- [ ] Latitude is `-90..90`, longitude is `-180..180`, and radius is positive.
- [ ] Only circular shape is supported.
- [ ] Status changes reject unsupported values.
- [ ] Assigned vehicle groups cannot be empty unless product rules intentionally allow organization-wide geofences.

**Verification:**
- [ ] Focused domain tests cover valid creation, invalid coordinates/radius/name, update, status change, and archive/deactivate behavior.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Domain/Geofences/*`
- `tests/Fleety.Domain.Tests/Geofences/*`

**Estimated scope:** Medium

## Task 2: Add application contracts and service

**Description:** Add the application-facing geofence DTOs, request records, repository interface, and service methods.

**Acceptance criteria:**
- [ ] Service supports list, get, create, update, and status change.
- [ ] Service uses `ICurrentOrganizationContext` for organization scoping.
- [ ] Service validates that every assigned vehicle group exists in the current organization.
- [ ] Service returns existing `ApplicationResult<T>` errors for validation, conflict, and not found cases.
- [ ] DTO includes assigned vehicle group IDs and current status.

**Verification:**
- [ ] Compile-time coverage through endpoint/API tests or direct application tests.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Application/Geofences/*`
- `src/Fleety.Application/Fleet/IVehicleGroupRepository.cs` if a bulk lookup helper is needed

**Estimated scope:** Medium

## Task 3: Add EF mapping, migration, and repository

**Description:** Persist geofences and vehicle-group assignments with EF Core and expose them through an infrastructure repository.

**Acceptance criteria:**
- [ ] `FleetyDbContext` has `DbSet<Geofence>` and mapping for geofence fields.
- [ ] Assignment rows are persisted with a unique geofence/group relationship.
- [ ] Repository list excludes archived geofences by default.
- [ ] Repository queries are organization-scoped.
- [ ] Migration adds `fleety.geofences` and geofence assignment table.
- [ ] Infrastructure DI registers the repository.

**Verification:**
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice22\`
- [ ] Relevant infrastructure tests pass if added.

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/*`
- `src/Fleety.Infrastructure/Geofences/*`
- `src/Fleety.Infrastructure/Composition/ServiceCollectionExtensions.cs`

**Estimated scope:** Medium

## Task 4: Add geofence endpoint and DI registration

**Description:** Add authenticated minimal API endpoints for geofence management and register the service in the web host.

**Acceptance criteria:**
- [ ] `Program.cs` registers `GeofenceService`.
- [ ] `Program.cs` maps `app.MapGeofencesEndpoint()`.
- [ ] Endpoint methods map service errors to existing HTTP response conventions.
- [ ] Create returns `201 Created` with `/api/geofences/{id}`.
- [ ] Update/status changes return `200 OK`.

**Verification:**
- [ ] Endpoint compiles and unauthenticated API test rejects requests.

**Dependencies:** Task 2

**Files likely touched:**
- `src/Fleety.Web/Program.cs`
- `src/Fleety.Web/Api/GeofencesEndpoint.cs`

**Estimated scope:** Small

## Task 5: Add API tests

**Description:** Add E2E API coverage using authenticated test hosts and in-memory geofence repositories.

**Acceptance criteria:**
- [ ] Unauthenticated list request is rejected.
- [ ] List returns only current organization non-archived geofences.
- [ ] Create rejects vehicle groups from another organization.
- [ ] Create returns `201 Created` for valid circular geofence.
- [ ] Detail/update/status endpoints reject cross-organization access.
- [ ] Status endpoint supports active/inactive or equivalent accepted statuses.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice22-e2e\`

**Dependencies:** Tasks 2 and 4

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Api/GeofencesEndpointTests.cs`

**Estimated scope:** Medium

## Task 6: Update docs, project memory, and todo

**Description:** Record the new geofence management foundation and the intentionally deferred evaluation/event/UI work.

**Acceptance criteria:**
- [ ] `context.md` notes geofence domain/API foundation.
- [ ] `docs/architecture-context.md` records projects, repository, API, and deferred event processing.
- [ ] `docs/next-iteration-context.md` records Slice 22 completion and points next focus to evaluation/events or UI map rendering.
- [ ] `docs/user-manual.md` lists geofence management endpoints and clarifies event processing is not implemented yet.
- [ ] `tasks/slice-22-todo.md` is checked off as work progresses.

**Verification:**
- [ ] Docs do not claim entry/exit events, map rendering, alerts, or CSV export are implemented.

**Dependencies:** Tasks 1-5

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-22-todo.md`

**Estimated scope:** Small

## Task 7: Run final verification

**Description:** Run focused E2E tests, Release build, and full Release test suite using slice-specific artifact paths.

**Acceptance criteria:**
- [ ] Focused geofence/API tests pass.
- [ ] Release build succeeds with zero warnings.
- [ ] Full release test suite passes.
- [ ] Any migration generation, local database, or git limitations are documented in final handoff.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice22-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice22\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice22\`

**Dependencies:** Tasks 1-6

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Vehicle-group assignment semantics are broader than expected. | Medium | Start with explicit assigned group IDs, matching requirements; revisit organization-wide geofences only if requested. |
| Active schedules expand scope. | Medium | Keep schedule storage deferred or reserved; status controls active/inactive behavior in this slice. |
| Geofence evaluation sneaks into CRUD foundation. | High | Keep entry/exit processing and event history out of scope; plan it as Slice 23. |
| EF child collection mapping becomes awkward. | Medium | Reuse established private-list/field access patterns from trips or assignment history. |
| API verb mismatch with existing style. | Low | Use MVP-documented `PATCH` for update/status, and keep HTTP result mapping consistent with existing endpoints. |

## Open Questions

- Are geofences always assigned to one or more vehicle groups, or should an empty assignment mean organization-wide?
- Should geofence create/update/status changes write administrative audit records in the first foundation slice?
- Which statuses should be public: `Active`/`Inactive` only, or also `Archived` through a separate archive/delete endpoint?
- Should `Category` be free text in MVP or constrained to known values like depot, customer, restricted, service area?

## Parallelization Opportunities

- Domain tests and endpoint tests can be drafted in parallel after DTO/request names are fixed.
- Documentation can be updated after the final API shape is confirmed.
- Event processing and map rendering should wait until the persisted API contract is stable.
