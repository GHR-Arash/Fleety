# Slice 02B Todo: Schema Path and Driver Registry

## Task 1: Add EF Core Migration Path

**Description:** Make local schema evolution repeatable so new registry tables can be applied to PostgreSQL without deleting data or relying on `EnsureCreated`.

**Acceptance criteria:**

- [x] EF Core migration tooling is available through a documented command.
- [x] Initial migration covers current `FleetyDbContext` model, including Identity, organizations, vehicle groups, and vehicles.
- [x] Migration command is documented in architecture or next-iteration context.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [x] Migration can be generated or inspected successfully.
- [x] Local PostgreSQL database can be updated.

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `.config/dotnet-tools.json` if a local tool manifest is needed
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`

**Estimated scope:** Medium.

## Task 2: Verify Vehicle Registry Against PostgreSQL

**Description:** Complete the vehicle checkpoint by exercising the existing `/api/vehicles` APIs against the local PostgreSQL database and development sign-in flow.

**Acceptance criteria:**

- [x] Developer can create a vehicle in an existing vehicle group.
- [x] Developer can fetch vehicle detail.
- [x] Developer can update vehicle fields.
- [x] Developer can archive the vehicle.
- [x] Archived vehicle is excluded from active vehicle list.

**Verification:**

- [x] Manual local check completed against PostgreSQL.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 1.

**Files likely touched:**

- `tasks/slice-02-todo.md`
- `tasks/phase-01-todo.md`
- `context.md`
- `docs/next-iteration-context.md`

**Estimated scope:** Small.

## Checkpoint: Vehicle Registry Complete

- [x] PostgreSQL schema is current.
- [x] Vehicle create/detail/update/archive works locally.
- [x] Build and tests pass.
- [x] Task checklists reflect completed vehicle registry.

## Task 3: Add Driver Domain and Persistence

**Description:** Add drivers as organization-owned fleet actors with active, suspended, and archived states.

**Acceptance criteria:**

- [x] `Driver` domain entity exists with ID, organization ID, display name, contact fields, license number, license expiry, status, created/updated timestamps, and archived timestamp.
- [x] Driver display name is required and length-limited.
- [x] Driver can transition between active and suspended.
- [x] Archived drivers cannot be updated or suspended.
- [x] `FleetyDbContext` maps drivers under the `fleety` schema.

**Verification:**

- [x] Domain tests cover construction, validation, suspend/activate, and archive behavior.
- [x] Infrastructure tests cover EF mapping.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Domain/Fleet/**`
- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `tests/Fleety.Domain.Tests/Fleet/**`
- `tests/Fleety.Infrastructure.Tests/Persistence/**`

**Estimated scope:** Medium.

## Task 4: Add Driver Application Service and Repository

**Description:** Add driver use-case contracts and repository boundary for create, list, detail, update, archive, and status changes.

**Acceptance criteria:**

- [x] Driver DTO and create/update/status request contracts exist.
- [x] Driver service uses `ICurrentOrganizationContext` and never accepts client-provided organization IDs.
- [x] Active driver list excludes archived drivers.
- [x] Suspended drivers remain visible in active registry list with `Suspended` status.
- [x] Cross-organization driver access returns not found.

**Verification:**

- [x] Application tests cover organization scoping, archive exclusion, and status transitions.
- [x] Repository is registered in infrastructure composition.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Application/Fleet/**`
- `src/Fleety.Infrastructure/Fleet/**`
- `src/Fleety.Infrastructure/Composition/ServiceCollectionExtensions.cs`
- `tests/Fleety.Application.Tests/Fleet/**`
- `tests/Fleety.Infrastructure.Tests/Composition/**`

**Estimated scope:** Medium.

## Task 5: Add Driver APIs

**Description:** Expose authenticated endpoints for driver create, list, detail, update, archive, and status changes.

**Acceptance criteria:**

- [x] `GET /api/drivers` returns non-archived drivers for the current organization.
- [x] `GET /api/drivers/{driverId}` returns only current-organization drivers.
- [x] `POST /api/drivers` creates a driver for the current organization.
- [x] `PUT /api/drivers/{driverId}` updates driver profile fields.
- [x] `PUT /api/drivers/{driverId}/status` changes active/suspended status.
- [x] `DELETE /api/drivers/{driverId}` archives a driver.
- [x] Unauthenticated requests are rejected.

**Verification:**

- [x] E2E tests cover unauthenticated rejection.
- [x] E2E tests cover organization scoping.
- [x] E2E tests cover archive removing a driver from active list.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 4.

**Files likely touched:**

- `src/Fleety.Web/Api/**`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/**`

**Estimated scope:** Medium.

## Task 6: Verify Driver Registry and Update Context

**Description:** Run final automated verification, optionally check the driver APIs against PostgreSQL, and update project memory for the next device-registry slice.

**Acceptance criteria:**

- [x] Build and tests pass.
- [x] Manual driver create/update/status/archive check is completed or explicitly deferred.
- [x] Project context reflects driver registry status and next target.
- [x] Slice 02 and Phase 1 task files are updated.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 5.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `tasks/slice-02-todo.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-02b-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 02B Complete

- [x] Schema evolution path is repeatable.
- [x] Vehicle registry is manually verified against PostgreSQL.
- [x] Driver registry backend and APIs are implemented.
- [x] Driver behavior has automated coverage.
- [x] Build and tests pass.
- [x] Next implementation target is tracking device registry.
