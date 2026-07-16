# Slice 04 Plan: Latest Vehicle State Projection

## Overview

Project accepted telemetry into one latest operational state row per vehicle. This gives later live tracking APIs, SignalR, and map UI a stable read model without yet exposing the live API surface or realtime hub.

## Scope

- Latest vehicle state domain/read model.
- Deterministic vehicle state calculator.
- PostgreSQL persistence for latest state.
- Processing service that applies accepted telemetry to latest state.
- Integration from HTTP telemetry ingestion to processing.
- Tests for status rules, stale/offline handling, duplicate/idempotent processing, and out-of-order telemetry.
- Manual PostgreSQL verification and compact docs/context updates.

## Architecture Decisions

- Keep latest state as a separate projection from immutable telemetry records.
- Store one latest state row per organization/vehicle.
- Use `TelemetryRecord.DeviceTimestamp` to decide whether a telemetry record is newer than current state.
- Store `LastTelemetryRecordId` on latest state so repeated processing of the same telemetry record is idempotent.
- Do not regress latest state when older telemetry arrives after newer telemetry.
- Calculate status deterministically from telemetry fields and processing options.
- Treat missing ignition/speed data as `Unknown` unless offline timeout applies.
- Offline evaluation is included as a callable processing operation, but no scheduler is introduced in this slice.
- Do not publish SignalR updates from this slice; emit/publish integration belongs to the next realtime slice.

## Task List

### Phase 1: State Model and Rules

- [ ] Task 1: Add vehicle state domain model and statuses.
- [ ] Task 2: Add vehicle state calculator and options.

### Checkpoint: Domain Rules

- [ ] Moving, stopped, idle, offline, and unknown rules are covered by tests.
- [ ] Out-of-order and same-telemetry decisions are explicit.

### Phase 2: Persistence

- [ ] Task 3: Add latest state repository contract and DTO.
- [ ] Task 4: Add EF mapping, repository, and migration.

### Checkpoint: Persistence

- [ ] `latest_vehicle_states` exists in the `fleety` schema.
- [ ] Organization/vehicle uniqueness is enforced.
- [ ] Infrastructure tests pass.

### Phase 3: Processing Workflow

- [ ] Task 5: Add latest vehicle state processing service.
- [ ] Task 6: Connect HTTP telemetry ingestion to latest state processing.

### Checkpoint: Processing

- [ ] Accepted telemetry creates or updates latest state.
- [ ] Duplicate processing is idempotent.
- [ ] Older telemetry is stored but does not regress latest state.

### Phase 4: Verification and Documentation

- [ ] Task 7: Add E2E coverage for telemetry-to-latest-state persistence.
- [ ] Task 8: Manually verify latest state against PostgreSQL.
- [ ] Task 9: Update docs, project memory, and task tracking.

### Checkpoint: Slice 04 Complete

- [ ] Latest vehicle state is persisted.
- [ ] Status rules are tested.
- [ ] Out-of-order telemetry does not regress latest state.
- [ ] Build and tests pass.
- [ ] Next target is live tracking APIs.

## Planned State Shape

Minimum latest state fields:

- `OrganizationId`
- `VehicleId`
- `LastTelemetryRecordId`
- `Status`
- `Latitude`
- `Longitude`
- `SpeedKph`
- `HeadingDegrees`
- `IgnitionOn`
- `DeviceTimestamp`
- `ReceivedAt`
- `UpdatedAt`
- `IsStale`

Representative statuses:

- `Moving`
- `Idle`
- `Stopped`
- `Offline`
- `Unknown`

## Rule Defaults

- Moving: ignition is `true` and speed is greater than the moving threshold.
- Idle: ignition is `true` and speed is less than or equal to the moving threshold.
- Stopped: ignition is `false`.
- Unknown: ignition is missing, or speed is missing while ignition is `true`.
- Offline: latest accepted telemetry is older than the offline timeout at evaluation time.

Initial configurable defaults:

- Moving threshold: `5 kph`.
- Offline timeout: `5 minutes`.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Out-of-order telemetry regresses state | High | Compare device timestamps before updating and test older-after-newer paths. |
| Duplicate ingestion/process retries create inconsistent state | High | Store `LastTelemetryRecordId` and treat same record as already applied. |
| Idle rule needs duration semantics later | Medium | Use deterministic initial idle/stopped split now; refine with duration in a later operational rules slice. |
| Offline status needs scheduling | Medium | Implement callable offline evaluation now; defer hosted scheduler until observability/realtime needs are clearer. |
| Coupling ingestion directly to processing | Medium | Depend on a processing service interface from the ingestion workflow, keeping SignalR out of this slice. |

## Open Questions

- Should idle require duration now, or is ignition-on and below-threshold enough for Phase 1?
- Should offline evaluation run on telemetry ingestion only, or should the next slice add a hosted periodic evaluator?
- Should latest state include driver/device display fields now, or should live APIs join those later?

## Recommendation

- Use the simple deterministic idle rule in this slice.
- Add a callable offline evaluator but no scheduler.
- Keep latest state focused on operational state fields; live API enrichment can happen in the live tracking API slice.
