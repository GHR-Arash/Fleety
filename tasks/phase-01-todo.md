# Phase 1 Todo: Fleet Visibility MVP

## Task 1: Add EF Core and Local Persistence Foundation

**Description:** Add the persistence baseline needed by all tenant-owned fleet data.

**Acceptance criteria:**

- [x] EF Core packages and Npgsql provider are added to the appropriate projects.
- [x] `FleetyDbContext` exists in Infrastructure.
- [x] Web composition registers the database context from configuration.
- [x] Local database configuration is documented.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin\`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`

**Estimated scope:** Medium.

## Task 2: Implement Organization and User Access Foundation

**Description:** Make tenant isolation concrete with organization records, ASP.NET Core Identity, role conventions, and current user/organization context.

**Acceptance criteria:**

- [x] Organization persistence model exists.
- [x] ASP.NET Core Identity is configured for initial local auth.
- [x] Current organization/user context resolves from authenticated requests.
- [x] Role names for Organization Administrator, Fleet Manager, Dispatcher, Maintenance Manager, Driver, and Read-Only Viewer are defined.

**Verification:**

- [x] Unit tests cover role constants and organization context behavior.
- [x] Integration test proves unauthenticated access is rejected for a protected endpoint.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/Fleety.Application.Tests/**`
- `tests/Fleety.Infrastructure.Tests/**`

**Estimated scope:** Medium.

## Task 3: Implement Vehicle Groups

**Description:** Add vehicle groups as the first organization-owned authorization boundary for fleet data.

**Acceptance criteria:**

- [x] Vehicle group entity/model is organization-scoped.
- [x] Vehicle group create/list/update APIs exist.
- [x] Vehicle group queries are scoped to the current organization.
- [x] Basic Blazor/Razor UI exists for listing and creating groups.

**Verification:**

- [x] Integration tests prove cross-organization vehicle groups are not returned.
- [x] Build and tests pass.
- [x] Manual local check can create and list a group.

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 4: Implement Vehicle Registry

**Description:** Let authorized users create, list, edit, and archive vehicles within an organization and vehicle group.

**Acceptance criteria:**

- [x] Vehicle model includes plate number, VIN, manufacturer, model, year, type, fuel type, odometer, engine hours, capacity, and archived state.
- [x] Plate number uniqueness is enforced within an organization for active vehicles.
- [x] Vehicle APIs support create, list, detail, update, and archive.
- [x] Archived vehicles are excluded from active lists.

**Verification:**

- [x] Unit/integration tests cover uniqueness, archive behavior, and organization scoping.
- [x] Manual local check can create, edit, and archive a vehicle.

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 5: Implement Driver Registry

**Description:** Let authorized users create, list, edit, and suspend drivers.

**Acceptance criteria:**

- [x] Driver model includes display name, contact fields, license number, license expiry, status, and archived state.
- [x] Driver APIs support create, list, detail, update, and status change.
- [x] Suspended drivers are visible but blocked from new active assignments in later assignment task.

**Verification:**

- [x] Tests cover organization scoping and status transitions.
- [x] Manual local check can create and update a driver.

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 6: Implement Tracking Device Registry

**Description:** Register tracking devices and prepare device-key authentication for telemetry.

**Acceptance criteria:**

- [x] Device model includes external device ID, protocol, secret hash, status, and last seen timestamp. Assignment is deferred to Task 7.
- [x] Device APIs support create, list, detail, update status, and rotate secret.
- [x] Active external device ID is unique within an organization.
- [x] Device secrets are never stored in plain text.

**Verification:**

- [x] Tests cover uniqueness, secret hashing behavior, and inactive-device constraints.
- [x] Manual local check can register a device.

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 7: Implement Driver and Device Assignments

**Description:** Connect drivers and devices to vehicles while preserving assignment history and active uniqueness rules.

**Acceptance criteria:**

- [x] A vehicle can have only one active driver assignment.
- [x] A driver can have only one active vehicle assignment by default.
- [x] An active tracking device can be assigned to only one active vehicle.
- [x] Assignment start/end timestamps are preserved.

**Verification:**

- [x] Tests cover assignment conflicts, ending assignments, suspended driver rejection, and device uniqueness.
- [x] Manual local check can assign and unassign driver/device.

**Dependencies:** Task 4, Task 5, Task 6.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Checkpoint: Asset Registry

- [x] Build passes.
- [x] Tests pass.
- [x] Admin/dispatcher UI pages exist for groups, vehicles, drivers, devices, and assignments.
- [x] Organization isolation has integration coverage for all asset APIs.

Note: `dotnet test Fleety.slnx --configuration Release --no-build` passes. Full solution build passes with `-p:BaseOutputPath=.artifacts\release-bin-slice02e\`; default output remains affected by a stale `testhost` lock in `Fleety.Ingestion.Tests`.

## Task 8: Implement Administrative Audit Logging

**Description:** Record administrative changes from Phase 1 asset and assignment workflows.

**Acceptance criteria:**

- [x] Audit record model includes organization, actor, action, target, timestamp, and metadata.
- [x] Vehicle group, vehicle, driver, device, and assignment changes write audit records.
- [x] Audit writes do not expose secrets.

**Verification:**

- [x] Integration tests confirm representative audit records are written.
- [x] Build and tests pass with `-p:BaseOutputPath=.artifacts\release-bin-audit\`.

**Dependencies:** Task 7.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 9: Implement HTTP Telemetry Ingestion

**Description:** Accept device-authenticated HTTP telemetry and persist normalized telemetry records.

**Acceptance criteria:**

- [x] `POST /api/ingestion/http/telemetry` exists.
- [x] Device-key authentication validates active devices.
- [x] Idempotency key is required and enforced per device.
- [x] Payload validation covers coordinates, speed, heading, timestamp, and assignment presence.
- [x] Accepted telemetry stores device timestamp and received timestamp.

**Verification:**

- [x] Integration tests cover `202`, `400`, `401`, `403`, `409`, and `422`.
- [x] Duplicate telemetry does not create duplicate records.
- [x] Build and tests pass with `-p:BaseOutputPath=.artifacts\release-bin-slice03\`.

**Dependencies:** Task 7.

**Files likely touched:**

- `src/Fleety.Ingestion/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/Fleety.Ingestion.Tests/**`
- `tests/Fleety.Infrastructure.Tests/**`

**Estimated scope:** Medium.

## Task 10: Implement Latest Vehicle State Projection

**Description:** Convert accepted telemetry into the latest operational state for each vehicle.

**Acceptance criteria:**

- [x] Latest vehicle state model exists.
- [x] Newer telemetry updates latest state.
- [x] Older out-of-order telemetry is stored but does not regress latest state.
- [x] Status rules cover moving, stopped, idle, offline, and unknown.

**Verification:**

- [x] Processing tests cover all status rules, stale/offline handling, duplicate telemetry, and out-of-order telemetry.
- [x] Build and tests pass.

**Dependencies:** Task 9.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Processing/**`
- `src/Fleety.Infrastructure/**`
- `tests/Fleety.Processing.Tests/**`

**Estimated scope:** Medium.

Note: implemented in Slice 04 with `AddLatestVehicleStates`. Runtime HTTP telemetry returned `202`; direct PostgreSQL projection query was blocked by Docker pipe permissions after escalation was not approved.

## Task 11: Implement Live Tracking APIs

**Description:** Expose latest vehicle state, vehicle detail, search, filters, and recent trail to authorized clients.

**Acceptance criteria:**

- [x] `GET /api/live/vehicles` supports status/group/search filters.
- [x] `GET /api/live/vehicles/{vehicleId}` returns selected vehicle details.
- [x] `GET /api/live/vehicles/{vehicleId}/trail` returns recent telemetry trail.
- [x] All live APIs enforce organization and vehicle-group authorization.

**Verification:**

- [x] Integration tests cover filters, search, detail, trail, organization isolation, and vehicle-group isolation.
- [x] Build and tests pass.

**Dependencies:** Task 10.

**Files likely touched:**

- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/Fleety.Application.Tests/**`
- `tests/Fleety.Infrastructure.Tests/**`

**Estimated scope:** Medium.

Note: implemented in Slice 05. Runtime verification confirmed telemetry ingestion followed by live list/detail/trail reads against PostgreSQL.

## Task 12: Implement SignalR Live Tracking Hub

**Description:** Push latest vehicle state updates to authorized browser clients.

**Acceptance criteria:**

- [x] `/hubs/live-tracking` exists.
- [x] Clients can subscribe by organization fleet, vehicle group, or vehicle.
- [x] Hub subscriptions enforce organization and vehicle-group authorization.
- [x] Accepted telemetry publishes `VehicleStateUpdated`.

**Verification:**

- [x] Integration tests prove unauthorized clients cannot receive another group's updates.
- [x] Test or manual check proves a telemetry post emits a live update.
- [x] Build and tests pass.

**Dependencies:** Task 10, Task 11.

**Files likely touched:**

- `src/Fleety.Web/**`
- `src/Fleety.Application/**`
- `src/Fleety.Processing/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

Note: implemented in Slice 06. Runtime verification confirmed authenticated hub negotiate succeeds; automated tests cover hub auth/access, publisher payload/group targeting, and telemetry-to-publisher behavior.

## Checkpoint: Telemetry to Realtime

- [x] Valid telemetry creates normalized telemetry.
- [x] Latest vehicle state updates.
- [x] SignalR publishes authorized updates.
- [x] Duplicate and out-of-order telemetry behavior is tested.

## Task 13: Implement Live Tracking UI Shell

**Description:** Create the dispatcher live tracking page and connect it to live tracking APIs.

**Acceptance criteria:**

- [x] Live tracking page route exists.
- [x] Page shows map area, vehicle list/search/filter controls, and selected vehicle detail panel.
- [x] Initial vehicle state loads from API.
- [x] UI handles empty, loading, and unauthorized states.

**Verification:**

- [ ] Manual local check loads the live tracking page.
- [x] UI/component tests or E2E smoke test cover page render.
- [x] Build and tests pass.

**Dependencies:** Task 11.

**Files likely touched:**

- `src/Fleety.Web/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

Note: implemented in Slice 07 with protected `/live` Blazor UI shell. Scripted local runtime probe was inconclusive under the current Windows user because the app did not become reachable before timeout and logged existing DPAPI key decrypt errors; automated in-memory server render coverage passes.

## Task 14: Integrate MapLibre Markers and Trails

**Description:** Render authorized vehicles and recent trails on the map.

**Acceptance criteria:**

- [x] MapLibre map initializes on the live tracking page.
- [x] Vehicle markers use status-specific visual treatment.
- [x] Selecting a vehicle centers or highlights it.
- [x] Recent trail renders for selected vehicle.

**Verification:**

- [ ] Manual browser check confirms map, markers, selection, and trail render.
- [x] Build and tests pass.

**Dependencies:** Task 13.

**Files likely touched:**

- `src/Fleety.Web/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

Note: implemented in Slice 08 with `LiveMap.razor` and collocated MapLibre interop. Automated build and smoke tests pass; manual browser verification remains blocked by the current Windows user's local DPAPI/request environment.

## Task 15: Connect SignalR Updates to Live Map

**Description:** Update the live tracking UI in real time when accepted telemetry changes vehicle state.

**Acceptance criteria:**

- [x] Live tracking page connects to `/hubs/live-tracking`.
- [x] `VehicleStateUpdated` updates marker position/status without page refresh.
- [x] Selected vehicle detail panel updates when its vehicle changes.
- [x] Connection loss/reconnect state is visible.

**Verification:**

- [ ] Manual check posts telemetry and sees map update without refresh.
- [x] E2E or integration test covers live update path if feasible.
- [x] Build and tests pass.

**Dependencies:** Task 12, Task 14.

**Files likely touched:**

- `src/Fleety.Web/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

Note: implemented in Slice 09 with a browser-side SignalR JS module for `/live`, page-local update application, selected detail/trail refresh, and connection state UI. Automated tests pass; full signed-in browser verification remains blocked by the current Windows DPAPI key environment.

## Task 16: Final Phase 1 Verification and Documentation

**Description:** Verify the full live visibility loop and update project memory for Phase 2.

**Acceptance criteria:**

- [ ] Full local flow works from asset setup to telemetry post to live map update.
- [x] Organization and vehicle-group isolation is verified across API, UI, and SignalR.
- [x] Phase 1 docs reflect actual commands, architecture, and known limitations.
- [x] Phase 2 entry context is documented.

**Verification:**

- [x] `dotnet restore Fleety.slnx`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`
- [ ] Manual end-to-end live tracking check.

**Dependencies:** Task 1 through Task 15.

**Files likely touched:**

- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/product-decisions.md`
- `context.md`
- `tasks/phase-01-todo.md`

**Estimated scope:** Small.

Note: implemented in Slice 10. Final automated verification passes with `.artifacts\release-bin-phase01-final\` and 183/183 tests. Local PostgreSQL migration path is up to date. Development bootstrap/sign-in works and signed-in `/live` returns `200 OK`; visual browser verification of MapLibre tiles and no-refresh marker movement remains manual.

## Checkpoint: Phase 1 Complete

- [x] Fleet asset registry works.
- [x] HTTP telemetry ingestion works.
- [x] Latest vehicle state works.
- [x] Live tracking APIs work.
- [x] SignalR updates work.
- [x] Live map updates without refresh.
- [x] Build and tests pass.

Note: The no-refresh live map path is covered by SignalR publisher/hub tests, update-helper tests, and `/live` smoke tests. A final interactive browser check is still recommended for tile rendering and visual marker movement.
