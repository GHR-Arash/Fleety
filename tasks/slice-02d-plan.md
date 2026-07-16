# Slice 02D Plan: Driver and Device Assignment Workflows

## Overview

Build the assignment layer that connects active drivers and active tracking devices to active vehicles while preserving history. This slice completes the backend/API assignment workflows needed before HTTP telemetry can resolve an assigned vehicle from an authenticated device.

## Scope

- Driver-to-vehicle assignment history.
- Device-to-vehicle assignment history.
- Active uniqueness rules for vehicles, drivers, and devices.
- Organization-scoped APIs and PostgreSQL persistence.
- Concise user manual and project context updates.

## Architecture Decisions

- Use separate `DriverAssignment` and `DeviceAssignment` domain entities because they have different eligibility rules and future read paths.
- Use `StartedAt` and nullable `EndedAt`; `EndedAt = null` means active.
- End assignments by setting `EndedAt`, never by deleting or overwriting history.
- Keep assignments organization-scoped and validate vehicle/driver/device ownership through current organization context.
- Block new active assignments for archived vehicles, suspended/archived drivers, and inactive/archived devices.
- Keep assignment APIs backend-first; UI pages remain part of Slice 02 Task 10.

## Task List

### Phase 1: Domain and Persistence

- [ ] Task 1: Add assignment domain entities and rules.
- [ ] Task 2: Add EF mapping, repositories, and migration.

### Checkpoint: Foundation

- [ ] Assignment tables exist in the `fleety` schema.
- [ ] Domain and infrastructure tests pass.
- [ ] Migration applies to local PostgreSQL.

### Phase 2: Driver Assignment Workflow

- [ ] Task 3: Add driver assignment application service.
- [ ] Task 4: Add driver assignment APIs and E2E tests.

### Checkpoint: Driver Assignments

- [ ] A vehicle can have only one active driver assignment.
- [ ] A driver can have only one active vehicle assignment.
- [ ] Ended driver assignment history is preserved.

### Phase 3: Device Assignment Workflow

- [ ] Task 5: Add device assignment application service.
- [ ] Task 6: Add device assignment APIs and E2E tests.

### Checkpoint: Device Assignments

- [ ] A vehicle can have only one active device assignment.
- [ ] A device can have only one active vehicle assignment.
- [ ] Inactive/archived devices cannot be assigned.

### Phase 4: Verification and Documentation

- [ ] Task 7: Manually verify assignment workflows against PostgreSQL.
- [ ] Task 8: Update docs, task tracking, and user manual.

### Checkpoint: Slice 02D Complete

- [ ] Build passes.
- [ ] Tests pass.
- [ ] Driver/device assignment flows work locally.
- [ ] Next implementation target is administrative audit logging or asset registry UI, depending on priority.

## Planned API Surface

Driver assignments:

- `POST /api/driver-assignments`
- `PATCH /api/driver-assignments/{assignmentId}/end`
- `GET /api/drivers/{driverId}/assignments`

Device assignments:

- `POST /api/vehicles/{vehicleId}/device-assignment`
- `DELETE /api/vehicles/{vehicleId}/device-assignment`
- `GET /api/vehicles/{vehicleId}/device-assignments`

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Assignment uniqueness races | Medium | Add repository checks now; consider filtered unique indexes if EF/Npgsql mapping remains clean. |
| Ambiguous end timestamp rules | Medium | Let application use server UTC time by default; accept explicit timestamp only if needed later. |
| Vehicle/device/driver archive interactions | Medium | Block new assignments to inactive assets; preserve old history when assets are archived. |
| API route mismatch with later UI | Low | Follow routes already listed in the MVP spec where possible. |

## Open Questions

- Should ending an assignment accept an explicit end timestamp now, or always use server time?
- Should assigning a new driver/device automatically end the current active assignment, or return a conflict requiring explicit end first?

## Recommendation

- Use server time for `EndedAt` in this slice.
- Return conflict for active assignment replacement; require explicit end before a new assignment.
