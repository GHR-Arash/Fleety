# Slice 02D Todo: Driver and Device Assignment Workflows

## Task 1: Add Assignment Domain Entities

**Description:** Add `DriverAssignment` and `DeviceAssignment` domain models with active/history behavior.

**Acceptance criteria:**

- [x] `DriverAssignment` includes ID, organization ID, vehicle ID, driver ID, started timestamp, optional ended timestamp, and optional created-by user ID.
- [x] `DeviceAssignment` includes ID, organization ID, vehicle ID, tracking device ID, started timestamp, optional ended timestamp, and optional created-by user ID.
- [x] Active assignment is represented by `EndedAt == null`.
- [x] Ending an assignment sets `EndedAt` once and does not overwrite history.
- [x] Invalid IDs or invalid end ordering are rejected.

**Verification:**

- [x] Domain tests cover construction, active state, end behavior, double-end rejection, and invalid end ordering.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Domain/Fleet/**`
- `tests/Fleety.Domain.Tests/Fleet/**`

**Estimated scope:** Medium.

## Task 2: Add Assignment Persistence and Migration

**Description:** Persist assignment history in PostgreSQL and expose repository operations for assignment workflows.

**Acceptance criteria:**

- [x] `FleetyDbContext` maps `driver_assignments` and `device_assignments` under the `fleety` schema.
- [x] Repositories can add, get, list history, find active by vehicle, find active by driver/device, and save changes.
- [x] Indexes support organization/vehicle active lookup and organization/driver-device active lookup.
- [x] Repositories are registered in infrastructure composition.
- [x] `AddAssignments` migration exists.

**Verification:**

- [x] Infrastructure tests cover EF mapping and DI registration.
- [x] `.\scripts\ef.ps1 migrations add AddAssignments ...` succeeds.
- [x] `.\scripts\ef.ps1 database update ...` succeeds.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Fleet/**`
- `src/Fleety.Infrastructure/Composition/ServiceCollectionExtensions.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/**`
- `tests/Fleety.Infrastructure.Tests/**`

**Estimated scope:** Medium.

## Task 3: Add Driver Assignment Application Service

**Description:** Add driver assignment workflows for assign, end, and list driver history.

**Acceptance criteria:**

- [x] Assign rejects missing or cross-organization vehicles/drivers.
- [x] Assign rejects archived vehicles and suspended/archived drivers.
- [x] Assign rejects when the vehicle already has an active driver assignment.
- [x] Assign rejects when the driver already has an active vehicle assignment.
- [x] End assignment closes only current-organization active assignments.
- [x] Driver history list returns assignments ordered newest first.

**Verification:**

- [x] Application tests cover successful assign/end/list.
- [x] Application tests cover active uniqueness conflicts.
- [x] Application tests cover suspended/archived/cross-organization rejection.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Application/Fleet/**`
- `tests/Fleety.Application.Tests/Fleet/**`

**Estimated scope:** Medium.

## Task 4: Add Driver Assignment APIs

**Description:** Expose authenticated driver assignment endpoints.

**Acceptance criteria:**

- [x] `POST /api/driver-assignments` creates an active driver assignment.
- [x] `PATCH /api/driver-assignments/{assignmentId}/end` ends an active assignment.
- [x] `GET /api/drivers/{driverId}/assignments` returns driver assignment history.
- [x] Unauthenticated requests are rejected.
- [x] Conflict and validation errors map to deterministic HTTP status codes.

**Verification:**

- [x] E2E tests cover unauthenticated rejection.
- [x] E2E tests cover successful assign/end/list.
- [x] E2E tests cover active uniqueness conflicts.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Web/Api/**`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/**`

**Estimated scope:** Medium.

## Task 5: Add Device Assignment Application Service

**Description:** Add device assignment workflows for assign, end, and list vehicle device history.

**Acceptance criteria:**

- [x] Assign rejects missing or cross-organization vehicles/devices.
- [x] Assign rejects archived vehicles and inactive/archived devices.
- [x] Assign rejects when the vehicle already has an active device assignment.
- [x] Assign rejects when the device already has an active vehicle assignment.
- [x] End assignment closes the current active device assignment for the vehicle.
- [x] Vehicle device history list returns assignments ordered newest first.

**Verification:**

- [x] Application tests cover successful assign/end/list.
- [x] Application tests cover active uniqueness conflicts.
- [x] Application tests cover inactive/archived/cross-organization rejection.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Application/Fleet/**`
- `tests/Fleety.Application.Tests/Fleet/**`

**Estimated scope:** Medium.

## Task 6: Add Device Assignment APIs

**Description:** Expose authenticated vehicle device assignment endpoints.

**Acceptance criteria:**

- [x] `POST /api/vehicles/{vehicleId}/device-assignment` assigns an active tracking device to a vehicle.
- [x] `DELETE /api/vehicles/{vehicleId}/device-assignment` ends the active device assignment for the vehicle.
- [x] `GET /api/vehicles/{vehicleId}/device-assignments` returns vehicle device assignment history.
- [x] Unauthenticated requests are rejected.
- [x] Conflict and validation errors map to deterministic HTTP status codes.

**Verification:**

- [x] E2E tests cover unauthenticated rejection.
- [x] E2E tests cover successful assign/end/list.
- [x] E2E tests cover active uniqueness conflicts.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 5.

**Files likely touched:**

- `src/Fleety.Web/Api/**`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/**`

**Estimated scope:** Medium.

## Task 7: Manual PostgreSQL Verification

**Description:** Verify assignment workflows against the real local PostgreSQL database.

**Acceptance criteria:**

- [x] Driver assign/end/history works against local PostgreSQL.
- [x] Device assign/end/history works against local PostgreSQL.
- [x] Active uniqueness conflicts are manually verified.
- [x] Suspended driver and inactive device rejection are manually verified.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`
- [x] Manual PostgreSQL assignment check completed.

**Dependencies:** Task 4 and Task 6.

**Files likely touched:**

- None expected beyond verification notes.

**Estimated scope:** Small.

## Task 8: Update Documentation and Task Tracking

**Description:** Update user-facing and project-memory artifacts for assignment workflows.

**Acceptance criteria:**

- [x] `docs/user-manual.md` describes assignment endpoints concisely.
- [x] `context.md`, architecture context, next-iteration context, and task files reflect completed assignment workflows.
- [x] `tasks/slice-02-todo.md` and `tasks/phase-01-todo.md` mark assignment tasks complete.
- [x] Next target is administrative audit logging or asset registry UI.

**Verification:**

- [x] Documentation is compact and current.
- [x] No stale "assignment not implemented" user manual text remains.

**Dependencies:** Task 7.

**Files likely touched:**

- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/slice-02-todo.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-02d-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 02D Complete

- [x] Driver assignments are persisted with history.
- [x] Device assignments are persisted with history.
- [x] Active uniqueness is enforced.
- [x] PostgreSQL manual verification is complete.
- [x] Build and tests pass.
- [x] User manual is updated.
