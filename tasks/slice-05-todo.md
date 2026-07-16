# Slice 05 Todo: Live Tracking APIs

## Task 1: Define Live Tracking Application Contracts

**Description:** Add DTOs, request records, and service result shapes for live vehicle summaries, vehicle detail, and trail points.

**Acceptance criteria:**

- [x] `LiveVehicleSummaryDto` includes vehicle identity, group, plate number, optional driver/device summary, latest status, coordinates, speed, heading, ignition, timestamps, and stale flag.
- [x] `LiveVehicleDetailDto` includes summary fields plus vehicle metadata useful for a selected detail panel.
- [x] `LiveVehicleTrailPointDto` includes telemetry record ID, device timestamp, received timestamp, coordinates, speed, heading, and ignition.
- [x] Request records exist for list filters and trail query options with bounded limits.

**Verification:**

- [x] Application project builds.
- [x] DTOs are used by tests without Web dependencies.

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Application/LiveTracking/**`
- `tests/Fleety.Application.Tests/**`

**Estimated scope:** Small.

## Task 2: Add Live Tracking Repository Ports

**Description:** Define read-oriented repository contracts needed by live tracking without exposing EF details to the application service.

**Acceptance criteria:**

- [x] A repository method lists live vehicle summaries by organization with optional status, vehicle group, search, and limit inputs.
- [x] A repository method gets one live vehicle detail by organization and vehicle ID.
- [x] A repository method lists recent telemetry trail points by organization and vehicle ID with optional since/limit inputs.
- [x] Query result types include enough fields to enforce vehicle-group access in the service.

**Verification:**

- [x] Application project builds.
- [x] Application tests can fake repository responses.

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Application/LiveTracking/**`
- `src/Fleety.Application/Telemetry/**`

**Estimated scope:** Medium.

## Task 3: Implement Live Tracking Service and Authorization Filtering

**Description:** Add the application service that applies current organization context, vehicle-group authorization, filters, and result mapping.

**Acceptance criteria:**

- [x] List calls are scoped to `ICurrentOrganizationContext.OrganizationId`.
- [x] If current context has vehicle group IDs, list/detail/trail calls only return vehicles inside those groups.
- [x] Detail and trail return not-found for missing, archived, cross-organization, or unauthorized vehicles.
- [x] Vehicles with no latest telemetry appear in list/detail as `Unknown` with null location fields.
- [x] Invalid limits are normalized to safe defaults/max values.

**Verification:**

- [x] Application tests cover organization scoping, vehicle-group filtering, status filter, search pass-through, missing vehicle, and limit normalization.

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Application/LiveTracking/**`
- `tests/Fleety.Application.Tests/LiveTracking/**`

**Estimated scope:** Medium.

## Task 4: Implement EF Live Tracking Queries

**Description:** Add infrastructure query implementation using PostgreSQL-backed EF queries over vehicles, assignments, latest states, devices, drivers, and telemetry records.

**Acceptance criteria:**

- [x] Live list includes active vehicles, latest state when present, active device assignment/device when present, and active driver assignment/driver when present.
- [x] Status filter handles latest-state statuses and `Unknown` for vehicles without state.
- [x] Search matches plate number, external device ID, driver display name, manufacturer, and model case-insensitively.
- [x] Detail query returns one active vehicle with optional latest state and active assignments.
- [x] Trail query returns bounded telemetry points for the requested organization/vehicle ordered for client rendering.

**Verification:**

- [ ] Infrastructure tests seed representative data and prove list/detail/trail query behavior.
- [x] Build passes with `-p:BaseOutputPath=.artifacts\release-bin-slice05\`.

Note: EF query behavior was verified against the real local PostgreSQL-backed app during runtime verification.

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Infrastructure/LiveTracking/**`
- `src/Fleety.Infrastructure/Composition/ServiceCollectionExtensions.cs`
- `tests/Fleety.Infrastructure.Tests/**`

**Estimated scope:** Medium.

## Task 5: Add Web Live Tracking Endpoints

**Description:** Expose the live tracking service through authenticated JSON endpoints.

**Acceptance criteria:**

- [x] `GET /api/live/vehicles` maps query filters and returns summaries.
- [x] `GET /api/live/vehicles/{vehicleId}` returns detail or `404`.
- [x] `GET /api/live/vehicles/{vehicleId}/trail` returns recent trail or `404`.
- [x] All endpoints require user authentication.
- [x] Web composition registers the live tracking service and repository.

**Verification:**

- [x] E2E tests cover anonymous rejection and authenticated success for all three endpoints.
- [x] Endpoint error mapping matches existing API conventions.

**Dependencies:** Task 4.

**Files likely touched:**

- `src/Fleety.Web/Api/LiveTrackingEndpoint.cs`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 6: Add End-to-End Filter and Trail Coverage

**Description:** Prove live tracking APIs work through the real Web/Application/Infrastructure seams.

**Acceptance criteria:**

- [x] List endpoint returns vehicles with and without latest state.
- [x] Status, vehicle group, and search filters work.
- [x] Detail endpoint returns selected latest state and assignment summaries.
- [x] Trail endpoint returns recent telemetry points and respects limit/since options.
- [x] Cross-organization or unauthorized vehicle-group access does not leak data.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice05\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice05\`

**Dependencies:** Task 5.

**Files likely touched:**

- `tests/Fleety.E2E.Tests/Api/**`

**Estimated scope:** Medium.

## Task 7: Manual Local Verification

**Description:** Verify the live tracking endpoints against the local development app and PostgreSQL database.

**Acceptance criteria:**

- [x] Local migrations are applied.
- [x] Development bootstrap/sign-in works.
- [x] Asset setup plus telemetry post creates data visible through `/api/live/vehicles`.
- [x] Detail and trail endpoints return the expected vehicle data.

**Verification:**

- [ ] `docker compose up -d postgres`
- [x] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] Manual HTTP checks return expected JSON.

**Dependencies:** Task 6.

**Files likely touched:** None expected beyond notes.

**Estimated scope:** Small.

## Task 8: Update Documentation and Project Memory

**Description:** Keep project memory and user-facing docs current for the new live tracking API surface.

**Acceptance criteria:**

- [x] `context.md`, `docs/architecture-context.md`, and `docs/next-iteration-context.md` mention live tracking APIs.
- [x] `docs/user-manual.md` documents the new endpoints and current limitations.
- [x] `tasks/phase-01-todo.md` marks Task 11 complete.
- [x] Next target is SignalR live tracking hub.

**Verification:**

- [x] Documentation is compact and current.
- [x] No stale "live tracking APIs not implemented" text remains.

**Dependencies:** Task 7.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-05-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 05 Complete

- [x] Live vehicle list API works.
- [x] Live vehicle detail API works.
- [x] Recent trail API works.
- [x] Organization and vehicle-group authorization are tested.
- [x] Build and tests pass.
- [x] Project docs are current.
