# Slice 02F Plan: Administrative Audit Logging

## Overview

Add organization-scoped audit records for administrative fleet asset changes. This completes the asset registry backend traceability requirement before telemetry ingestion starts.

## Scope

- Audit record domain model and persistence.
- Audit writer application port and repository.
- Audit writes for vehicle groups, vehicles, drivers, tracking devices, driver assignments, and device assignments.
- Tests proving representative audit records are written and device secrets are not stored.
- Concise project memory and task tracking updates.

## Architecture Decisions

- Write audit records from application services, not API endpoints or Blazor pages, so API and UI workflows share the same audit behavior.
- Store audit records as append-only organization-scoped rows in the `fleety` schema.
- Include actor user ID when available from `ICurrentOrganizationContext`; allow null actor only for future system/device workflows.
- Use stable action and target strings rather than a public enum until the event catalog stabilizes.
- Store metadata as structured JSON and explicitly whitelist fields per workflow.
- Never store plaintext device secrets, secret hashes, or credential material in audit metadata.
- Do not add audit log browsing UI in this slice; this slice is write-side traceability only.

## Task List

### Phase 1: Audit Foundation

- [ ] Task 1: Add audit domain model and action constants.
- [ ] Task 2: Add EF mapping, repository, DI registration, and migration.

### Checkpoint: Foundation

- [ ] Audit records persist in the `fleety.audit_records` table.
- [ ] Audit records are organization-scoped and append-only.
- [ ] Domain and infrastructure tests pass.

### Phase 2: Asset Workflow Audits

- [ ] Task 3: Add audit writer application contract.
- [ ] Task 4: Audit vehicle group, vehicle, and driver workflows.
- [ ] Task 5: Audit tracking device workflows without exposing secrets.

### Checkpoint: Asset Audits

- [ ] Create/update/archive/status actions write audit records.
- [ ] Device create/status/rotate actions write audit records without secrets or hashes.
- [ ] Application tests pass.

### Phase 3: Assignment Workflow Audits

- [ ] Task 6: Audit driver and device assignment workflows.
- [ ] Task 7: Add E2E coverage for representative audited API flows.

### Checkpoint: Assignment Audits

- [ ] Assign/end actions write audit records.
- [ ] Audit records include target IDs and safe metadata.
- [ ] E2E tests pass.

### Phase 4: Verification and Documentation

- [ ] Task 8: Manually verify audit records against PostgreSQL.
- [ ] Task 9: Update docs, project memory, and task tracking.

### Checkpoint: Slice 02F Complete

- [ ] Administrative asset and assignment changes are audited.
- [ ] Audit metadata does not expose secrets.
- [ ] Build and tests pass.
- [ ] Next implementation target is HTTP telemetry ingestion.

## Planned Audit Shape

Minimum audit record fields:

- `Id`
- `OrganizationId`
- `ActorUserId`
- `Action`
- `TargetType`
- `TargetId`
- `OccurredAt`
- `Metadata`

Representative actions:

- `VehicleGroup.Created`
- `VehicleGroup.Updated`
- `Vehicle.Created`
- `Vehicle.Updated`
- `Vehicle.Archived`
- `Driver.Created`
- `Driver.Updated`
- `Driver.StatusChanged`
- `Driver.Archived`
- `TrackingDevice.Created`
- `TrackingDevice.StatusChanged`
- `TrackingDevice.SecretRotated`
- `DriverAssignment.Created`
- `DriverAssignment.Ended`
- `DeviceAssignment.Created`
- `DeviceAssignment.Ended`

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Audit logging leaks device secrets | High | Whitelist metadata fields and add tests for create/rotate secret paths. |
| Audit writes are skipped by UI paths | High | Write from application services used by both APIs and Blazor pages. |
| Audit logging creates noisy service code | Medium | Add a small `IAuditWriter` abstraction with workflow-specific helper inputs. |
| Partial save behavior becomes ambiguous | Medium | Save audit record in the same EF unit of work as the changed aggregate where practical. |
| Action names drift over time | Low | Centralize action names in application constants. |

## Open Questions

- Should audit record detail endpoints be added later for administrators, or should audit logs remain internal until reporting work?
- Should failed administrative attempts be audited now, or deferred until security-sensitive auth/account work?

## Recommendation

- Keep this slice to successful administrative changes only.
- Defer audit browsing/search UI until dashboard/reports or security review scope.
