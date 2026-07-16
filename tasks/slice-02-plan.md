# Slice 02 Plan: Fleet Asset Registry

## Objective

Deliver the asset registry needed before telemetry can be accepted: vehicle groups, vehicles, drivers, tracking devices, driver/device assignments, and administrative audit records. This slice turns the tenant access foundation into usable fleet setup workflows while preserving organization isolation and preparing vehicle-group authorization for live tracking.

## Current Entry State

- Phase 1 Tasks 1 and 2 are complete.
- EF Core, PostgreSQL registration, `FleetyDbContext`, ASP.NET Core Identity, organization persistence, role constants, `ICurrentOrganizationContext`, and protected `/api/me` exist.
- No fleet asset entities or APIs exist yet.
- `ICurrentOrganizationContext.VehicleGroupIds` already exposes allowed group IDs from claims; this slice must make vehicle groups persistent and enforce organization scoping on all asset reads and writes.

## Scope

Included:

- Vehicle group persistence, APIs, and basic UI.
- Vehicle registry with archive behavior and organization-scoped active plate uniqueness.
- Driver registry with status transitions.
- Tracking device registry with secret hashing and rotation.
- Driver and device assignment history with active uniqueness rules.
- Administrative audit records for asset and assignment changes.
- Focused tests for domain rules, persistence constraints, API authorization/scoping, and representative UI smoke coverage.

Excluded:

- HTTP telemetry ingestion.
- Latest vehicle state.
- SignalR hubs.
- MapLibre live tracking UI.
- Trip, geofence, alert, dashboard, report, maintenance, MQTT, Redis, Orleans, and TimescaleDB work.

## Architecture Decisions

- Keep domain entities in `Fleety.Domain` and avoid leaking EF Core concerns into domain behavior.
- Put use-case boundaries and DTOs in `Fleety.Application`; keep web endpoints thin.
- Use `FleetyDbContext` as the persistence boundary for this slice.
- Enforce organization scoping in application/infrastructure queries, not only in UI.
- Treat vehicle-group access as a server-side authorization boundary for future live tracking, even if role-specific policy refinement remains minimal in this slice.
- Store device secrets only as hashes; return generated plaintext secrets only at creation/rotation boundaries.
- Preserve assignment history using start/end timestamps instead of overwriting assignment state.
- Write audit records from application workflows so API/UI paths share the same audit behavior.

## Dependency Graph

```text
Vehicle groups
  -> vehicle registry
  -> driver registry
  -> device registry
      -> driver/device assignments
          -> administrative audit logging
```

Vehicle groups must land first because vehicles and later authorization checks depend on them. Vehicles, drivers, and devices can be implemented after group contracts are stable. Assignments require all three registries. Audit logging should be wired after workflows exist so audit events are attached to real changes instead of speculative abstractions.

## Implementation Slices

### 1. Vehicle Groups

Add the first organization-owned fleet boundary with create/list/update behavior and a minimal management page. This establishes the pattern for scoped asset APIs.

Checkpoint:

- Cross-organization group list tests pass.
- Authenticated user can create and list groups locally.

### 2. Vehicles

Add vehicle records inside an organization and group, including archive behavior and active plate uniqueness.

Checkpoint:

- Active vehicle lists exclude archived vehicles.
- Plate uniqueness is enforced per organization for active vehicles.

### 3. Drivers

Add driver profiles and status transitions needed for later assignment validation.

Checkpoint:

- Drivers are organization-scoped.
- Suspended drivers remain visible but can be blocked by the assignment workflow.

### 4. Tracking Devices

Add tracking device records with secret hashing, active external-device uniqueness, and secret rotation.

Checkpoint:

- Device secrets are never persisted or returned in plain text except the one-time create/rotate response.
- Inactive-device constraints are test-covered.

### 5. Assignments

Add driver-to-vehicle and device-to-vehicle active assignment rules while preserving assignment history.

Checkpoint:

- One active driver per vehicle.
- One active vehicle per driver by default.
- One active vehicle per device.
- Ending an assignment preserves start/end timestamps.

### 6. Audit Logging

Record administrative changes for representative asset and assignment workflows without exposing secrets.

Checkpoint:

- Audit records include organization, actor, action, target, timestamp, and metadata.
- Tests prove representative audit records are written.

## Verification Strategy

Run after each task or small batch:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore
dotnet test Fleety.slnx --configuration Release --no-build
```

Run manually when UI changes:

```powershell
dotnet run --project src/Fleety.Web/Fleety.Web.csproj --urls http://127.0.0.1:5128
```

Manual slice-end flow:

1. Sign in as an organization administrator or dispatcher.
2. Create two vehicle groups.
3. Create a vehicle in one group.
4. Create a driver.
5. Register a tracking device and capture its one-time secret.
6. Assign the driver and device to the vehicle.
7. End and replace assignments.
8. Confirm archived vehicles disappear from active lists.
9. Confirm representative audit records are present.
10. Confirm a user scoped to one group cannot see assets from another group where group filtering applies.

## Parallelization

Safe after vehicle-group contracts are stable:

- Vehicle registry and driver registry can proceed in parallel.
- UI pages can follow API contracts once DTOs stabilize.
- Tests for persistence constraints can be added alongside endpoint work.

Sequential:

- Vehicle groups before vehicles.
- Vehicles, drivers, and devices before assignments.
- Workflow audit logging after the workflows exist.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Asset APIs duplicate scoping logic | Medium | Centralize organization-scoped query helpers or application services once repetition is visible. |
| Device secret handling leaks plaintext | High | Model one-time secret responses explicitly and assert persisted values are hashes. |
| Assignment rules become hard to reason about | High | Test active uniqueness and history behavior before adding UI polish. |
| UI auth assumptions hide server gaps | High | Keep integration tests focused on cross-organization and group-scoped data access. |
| Audit logging spreads across endpoints | Medium | Write audit records from shared application workflows, not individual UI components. |

## Open Questions

- Should vehicle-group management be restricted to Organization Administrator and Fleet Manager immediately, or should role-policy hardening wait until the broader user-management workflow exists?
- Should vehicle groups support archive/deactivate in this slice, or only create/list/update until downstream vehicle behavior is complete?
- Should the first development bootstrap seed organization/user/group data automatically, or remain a separate future task?
