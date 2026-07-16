# Slice 02 Todo: Fleet Asset Registry

## Task 1: Add Vehicle Group Domain and Persistence

**Description:** Add vehicle groups as organization-owned fleet boundaries and map them in `FleetyDbContext`.

**Acceptance criteria:**

- [x] `VehicleGroup` domain entity exists with ID, organization ID, name, optional description, status, created timestamp, and updated timestamp.
- [x] Vehicle group names are required and constrained to a practical maximum length.
- [x] `FleetyDbContext` exposes and maps vehicle groups under the `fleety` schema.
- [x] Vehicle group queries can be scoped by organization ID.

**Verification:**

- [x] Domain or persistence tests cover construction and EF mapping.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `tests/Fleety.Domain.Tests/**`
- `tests/Fleety.Infrastructure.Tests/**`

**Estimated scope:** Medium.

## Task 2: Add Vehicle Group Application Contracts

**Description:** Define the application-layer commands, queries, DTOs, and result behavior for creating, listing, and updating vehicle groups.

**Acceptance criteria:**

- [x] Create, list, and update contracts exist in `Fleety.Application`.
- [x] Contracts require the current organization context instead of accepting arbitrary organization IDs from clients.
- [x] Duplicate or invalid names return deterministic application errors.
- [x] List results are ordered predictably.

**Verification:**

- [x] Application tests cover validation and organization-scoped list behavior using fakes or test doubles where appropriate.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Application/**`
- `tests/Fleety.Application.Tests/**`

**Estimated scope:** Medium.

## Task 3: Add Vehicle Group APIs

**Description:** Expose authenticated endpoints for creating, listing, and updating vehicle groups.

**Acceptance criteria:**

- [x] `GET /api/vehicle-groups` returns only groups for the current organization.
- [x] `POST /api/vehicle-groups` creates a group for the current organization.
- [x] `PUT /api/vehicle-groups/{vehicleGroupId}` updates a group in the current organization.
- [x] Unauthenticated requests are rejected.

**Verification:**

- [x] Integration tests prove unauthenticated requests are rejected.
- [x] Integration tests prove cross-organization vehicle groups are not returned or updated.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Web/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 4: Add Basic Vehicle Group UI

**Description:** Add a minimal authenticated Blazor/Razor UI for listing and creating vehicle groups.

**Acceptance criteria:**

- [x] Vehicle group page route exists.
- [x] Page shows existing groups for the current organization.
- [x] Page supports creating a group.
- [x] UI handles loading, empty, validation, and unauthorized states.

**Verification:**

- [x] Manual local check can create and list a group.
- [x] UI smoke test or E2E test covers page render where feasible.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Web/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Checkpoint: Vehicle Groups

- [x] Build passes.
- [x] Tests pass.
- [x] Authenticated local user can create and list vehicle groups.
- [x] Cross-organization group isolation has integration coverage.

Manual authenticated UI verification is complete via the development bootstrap/sign-in flow in `tasks/slice-02a-plan.md` and `tasks/slice-02a-todo.md`.

## Task 5: Add Vehicle Domain, Persistence, and APIs

**Description:** Let authorized users create, list, update, detail, and archive vehicles inside an organization and vehicle group.

**Acceptance criteria:**

- [x] Vehicle model includes plate number, VIN, manufacturer, model, production year, type, fuel type, odometer, engine hours, capacity, vehicle group ID, and archived state.
- [x] Active plate number uniqueness is enforced within an organization.
- [x] Vehicle APIs support create, list, detail, update, and archive.
- [x] Archived vehicles are excluded from active lists by default.

**Verification:**

- [x] Tests cover active plate uniqueness, archive behavior, organization scoping, and invalid group rejection.
- [x] Manual local check can create, edit, and archive a vehicle.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 6: Add Driver Domain, Persistence, and APIs

**Description:** Let authorized users create, list, update, archive, and suspend drivers within an organization.

**Acceptance criteria:**

- [x] Driver model includes display name, contact fields, license number, license expiry, status, and archived state.
- [x] Driver APIs support create, list, detail, update, archive, and status change.
- [x] Suspended drivers remain visible but are represented distinctly for later assignment checks.
- [x] Driver queries are scoped to the current organization.

**Verification:**

- [x] Tests cover organization scoping and status transitions.
- [x] Manual local check can create and update a driver.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 7: Add Tracking Device Domain, Persistence, and APIs

**Description:** Register tracking devices and prepare device-key authentication for later telemetry ingestion.

**Acceptance criteria:**

- [x] Device model includes external device ID, protocol, secret hash, status, and last seen timestamp. Assignment is deferred to Task 9.
- [x] Device APIs support create, list, detail, update status, and rotate secret.
- [x] Active external device ID is unique within an organization.
- [x] Plaintext device secrets are never stored and are only returned on create/rotate.

**Verification:**

- [x] Tests cover uniqueness, secret hashing, rotation behavior, and inactive-device constraints.
- [x] Manual local check can register a device and rotate its secret.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Checkpoint: Core Registries

- [x] Build passes.
- [x] Tests pass.
- [x] Admin/dispatcher can manage vehicle groups, vehicles, drivers, and devices locally.
- [x] Organization isolation has integration coverage for all registry APIs.

## Task 8: Add Driver Assignment Workflow

**Description:** Assign drivers to vehicles while preserving assignment history and enforcing active uniqueness rules.

**Acceptance criteria:**

- [x] A vehicle can have only one active driver assignment.
- [x] A driver can have only one active vehicle assignment by default.
- [x] Suspended or archived drivers cannot receive new active assignments.
- [x] Assignment start and end timestamps are preserved.

**Verification:**

- [x] Tests cover assignment conflicts, ending assignments, suspended driver rejection, and organization scoping.
- [x] Manual local check can assign and unassign a driver.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 5, Task 6.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 9: Add Device Assignment Workflow

**Description:** Assign tracking devices to vehicles while preserving assignment history and enforcing active uniqueness rules.

**Acceptance criteria:**

- [x] An active tracking device can be assigned to only one active vehicle.
- [x] A vehicle can have only one active tracking device assignment.
- [x] Inactive or archived devices cannot receive new active assignments.
- [x] Assignment start and end timestamps are preserved.

**Verification:**

- [x] Tests cover device uniqueness, ending assignments, inactive-device rejection, and organization scoping.
- [x] Manual local check can assign and unassign a device.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 5, Task 7.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 10: Add Asset Registry UI Pages

**Description:** Add basic UI pages for vehicles, drivers, devices, and assignments using the APIs from this slice.

**Acceptance criteria:**

- [x] Vehicle page supports list, create, update, and archive.
- [x] Driver page supports list, create, update, and status change.
- [x] Device page supports list, create, update status, and rotate secret.
- [x] Assignment UI supports assigning and ending driver/device assignments.

**Verification:**

- [ ] Manual local check covers group, vehicle, driver, device, and assignment workflows.
- [x] UI smoke tests or E2E checks cover page render for core pages where feasible.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice02e\`

**Dependencies:** Task 8, Task 9.

**Files likely touched:**

- `src/Fleety.Web/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 11: Add Administrative Audit Logging

**Description:** Record administrative changes from vehicle group, vehicle, driver, device, and assignment workflows.

**Acceptance criteria:**

- [x] Audit record model includes organization, actor, action, target, timestamp, and metadata.
- [x] Representative create, update, archive, status, secret rotation, assign, and unassign actions write audit records.
- [x] Audit metadata does not expose plaintext device secrets.
- [x] Audit records are scoped by organization.

**Verification:**

- [x] Integration tests confirm representative audit records are written.
- [x] Tests confirm secret values are not stored in audit metadata.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-audit\`

**Dependencies:** Task 10.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 12: Final Slice Verification and Context Update

**Description:** Verify the complete asset registry flow and update project memory for the telemetry slice.

**Acceptance criteria:**

- [ ] Full local registry flow works from group creation through driver/device assignment.
- [ ] Organization and vehicle-group isolation is verified for asset APIs and UI.
- [ ] Phase 1 docs and project memory reflect the completed asset registry and known limitations.
- [ ] Next iteration context points to HTTP telemetry ingestion as the next slice.

**Verification:**

- [ ] `dotnet restore Fleety.slnx`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build`
- [ ] Manual local asset registry check.

**Dependencies:** Task 1 through Task 11.

**Files likely touched:**

- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/slice-02-todo.md`
- `tasks/phase-01-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 02 Complete

- [ ] Fleet asset registry works locally.
- [ ] Vehicle groups, vehicles, drivers, devices, and assignments are persisted.
- [ ] Organization isolation is covered by tests.
- [ ] Vehicle-group authorization foundation is ready for live tracking.
- [x] Administrative changes are audit logged.
- [x] Build and tests pass.
