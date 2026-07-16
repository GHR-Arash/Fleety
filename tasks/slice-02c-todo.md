# Slice 02C Todo: Tracking Device Registry

## Task 1: Add Tracking Device Domain and Secret Boundary

**Description:** Add the device domain model, status rules, and a minimal secret generation/hash boundary.

**Acceptance criteria:**

- [x] `TrackingDevice` domain entity exists with ID, organization ID, external device ID, protocol, secret hash, status, timestamps, and optional last-seen timestamp.
- [x] Device external ID and protocol are required and length-limited.
- [x] Device statuses support active, inactive, and archived.
- [x] Secret hash can be replaced without exposing plaintext from the entity.
- [x] Archived devices cannot be updated or reactivated.

**Verification:**

- [x] Domain tests cover construction, validation, status transitions, archive behavior, and secret-hash replacement.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Domain/Fleet/**`
- `src/Fleety.Application/Fleet/**`
- `tests/Fleety.Domain.Tests/Fleet/**`

**Estimated scope:** Medium.

## Task 2: Add Device Persistence and Migration

**Description:** Persist tracking devices in PostgreSQL through EF Core and make schema updates repeatable.

**Acceptance criteria:**

- [x] `FleetyDbContext` exposes and maps tracking devices under the `fleety` schema.
- [x] Device table includes indexes for organization/status and organization/external device ID/status.
- [x] Device repository supports add, detail, active list, active external ID existence, and save.
- [x] Repository is registered in infrastructure composition.
- [x] `AddTrackingDevices` migration exists.

**Verification:**

- [x] Infrastructure tests cover mapping and DI registration.
- [x] `.\scripts\ef.ps1 migrations add AddTrackingDevices ...` succeeds.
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

## Task 3: Add Device Application Service

**Description:** Add device workflows for create, list, detail, status update, and secret rotation.

**Acceptance criteria:**

- [x] Device DTO omits plaintext secret.
- [x] Create response includes one-time plaintext secret plus device DTO.
- [x] Rotate-secret response includes one-time plaintext secret plus device DTO.
- [x] Create rejects duplicate active external device IDs within the current organization.
- [x] List returns non-archived devices for the current organization.
- [x] Cross-organization detail/status/rotation attempts return not found.

**Verification:**

- [x] Application tests cover create, duplicate active external ID conflict, organization scoping, status update, and secret rotation.
- [x] Tests prove ordinary DTOs do not expose plaintext secrets.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Application/Fleet/**`
- `tests/Fleety.Application.Tests/Fleet/**`

**Estimated scope:** Medium.

## Task 4: Add Device APIs

**Description:** Expose authenticated management endpoints for tracking devices.

**Acceptance criteria:**

- [x] `GET /api/devices` returns non-archived devices for the current organization.
- [x] `GET /api/devices/{deviceId}` returns only current-organization devices.
- [x] `POST /api/devices` creates a device and returns the one-time secret.
- [x] `PUT /api/devices/{deviceId}/status` changes active/inactive status.
- [x] `POST /api/devices/{deviceId}/rotate-secret` rotates the secret and returns the new one-time secret.
- [x] Unauthenticated requests are rejected.

**Verification:**

- [x] E2E tests cover unauthenticated rejection.
- [x] E2E tests cover organization scoping.
- [x] E2E tests cover create and rotate-secret response shape.
- [x] E2E tests cover duplicate active external ID conflict.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Web/Api/**`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/**`

**Estimated scope:** Medium.

## Task 5: Manual Verification and Documentation

**Description:** Verify tracking devices against PostgreSQL and update project/user documentation.

**Acceptance criteria:**

- [x] Device create/list/detail/status/rotate-secret works against local PostgreSQL.
- [x] Duplicate active external device ID rejection is manually verified.
- [x] `docs/user-manual.md` describes device endpoints and secret behavior concisely.
- [x] `context.md`, architecture context, next-iteration context, and task files reflect completed device registry.
- [x] Next target is driver/device assignment workflows.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`
- [x] Manual PostgreSQL device check completed.

**Dependencies:** Task 4.

**Files likely touched:**

- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/slice-02-todo.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-02c-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 02C Complete

- [x] Tracking devices are persisted.
- [x] Secrets are hashed and plaintext is one-time only.
- [x] Device APIs are authenticated and organization-scoped.
- [x] PostgreSQL manual verification is complete.
- [x] Build and tests pass.
- [x] User manual is updated.
- [x] Next implementation target is assignment workflows.
