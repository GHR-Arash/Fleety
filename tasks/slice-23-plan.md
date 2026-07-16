# Slice 23 Plan: Geofence Entry/Exit Event Processing

## Overview

Add the first operational geofence processing slice. Accepted telemetry should be evaluated against active circular geofences assigned to the vehicle's group, persist entry/exit event history, and maintain per-vehicle/geofence inside-state so repeated telemetry inside or outside a boundary does not create duplicate events. This builds on Slice 22 geofence management without adding alerting, CSV export, map rendering, or UI.

## Scope

- Add geofence event domain types for `GeofenceEntered` and `GeofenceExited`.
- Add persisted geofence event history with organization, vehicle, geofence, source telemetry, timestamp, coordinates, and event type.
- Add persisted per-vehicle/geofence state to remember whether the vehicle was last known inside the geofence.
- Add application/processing contracts for geofence evaluation.
- Implement circular point-in-geofence evaluation using stored center/radius.
- Query active geofences assigned to the telemetry vehicle's current vehicle group.
- Invoke geofence processing from `HttpTelemetryIngestionService` after accepted telemetry is persisted.
- Add tests for first observation, enter, exit, no duplicate events, inactive/archived geofences, group filtering, and duplicate telemetry not processing events.
- Update docs, project memory, and slice todo state.

## Out of Scope

- Alert creation from geofence events.
- Geofence event APIs, UI, or CSV export.
- Live-map geofence rendering.
- Polygon geofences.
- Active schedule evaluation.
- Advanced GPS noise/hysteresis beyond duplicate suppression from persisted inside/outside state.
- Backfilling historical telemetry into geofence events.

## Architecture Decisions

- Put event and state domain types under `Fleety.Domain.Geofences` alongside geofence definitions.
- Put processing interfaces in `Fleety.Application.Geofences` and implementation in `Fleety.Processing.Geofences`, mirroring trip processing.
- Persist two tables:
  - `fleety.geofence_events`
  - `fleety.geofence_vehicle_states`
- Store one `GeofenceVehicleState` row per organization/vehicle/geofence to make crossing detection idempotent across process restarts.
- Do not create an event on the first observation; first telemetry only establishes inside/outside state. Events begin when a later accepted telemetry point changes the state.
- Use active `GeofenceStatuses.Active` geofences only.
- Evaluate geofences by vehicle group using active device assignment's resolved vehicle and vehicle group lookup from persistence.
- Keep event processing best-effort within the accepted telemetry transaction flow: if geofence processing fails, the accepted ingestion path should fail loudly in tests rather than silently dropping event history.

## Event Semantics

- Inside check: haversine distance from telemetry point to geofence center is less than or equal to `RadiusMeters`.
- First point for a vehicle/geofence:
  - Save state as inside or outside.
  - Do not emit an event.
- Later point:
  - outside -> inside emits `GeofenceEntered`.
  - inside -> outside emits `GeofenceExited`.
  - inside -> inside and outside -> outside emit no event.
- Duplicate telemetry is rejected before processing and must not create duplicate events.
- Out-of-order telemetry handling should be conservative:
  - If the telemetry timestamp is older than the stored state timestamp, do not change state or emit events.
  - This mirrors latest-state/trip safeguards against regressing current state.

## Task List

### Phase 1: Domain and Contracts

- [ ] Task 1: Add geofence event/state domain model and tests
- [ ] Task 2: Add application repository and processor contracts

### Checkpoint: Domain Contract

- [ ] Domain tests cover event creation, state creation/update, and out-of-order state rejection.
- [ ] Application contracts compile without touching ingestion.

### Phase 2: Processing and Persistence

- [ ] Task 3: Add EF mapping, migration, and infrastructure repository
- [ ] Task 4: Implement geofence processor
- [ ] Task 5: Add processing tests

### Checkpoint: Processing

- [ ] Enter/exit transitions produce exactly one event.
- [ ] Repeated telemetry inside/outside produces no duplicate events.
- [ ] Inactive/archived geofences and unrelated vehicle groups are ignored.
- [ ] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice23-processing\`

### Phase 3: Ingestion Integration

- [ ] Task 6: Wire geofence processing into accepted HTTP telemetry ingestion
- [ ] Task 7: Add E2E ingestion tests for geofence events

### Checkpoint: Accepted Telemetry Flow

- [ ] Accepted telemetry invokes geofence processing after persistence.
- [ ] Duplicate idempotency keys do not invoke geofence processing.
- [ ] Existing latest state, trip, and live update behavior remains unchanged.
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice23-e2e\`

### Phase 4: Documentation and Verification

- [ ] Task 8: Update docs, project memory, and slice todo
- [ ] Task 9: Run final verification

### Checkpoint: Complete

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice23\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice23\`
- [ ] `context.md`, `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `docs/user-manual.md` describe geofence event processing and remaining deferred features.

## Detailed Tasks

## Task 1: Add geofence event/state domain model and tests

**Description:** Add domain entities/constants for geofence events and per-vehicle/geofence state.

**Acceptance criteria:**
- [ ] `GeofenceEvent` stores organization, vehicle, geofence, telemetry record, event type, timestamp, latitude, and longitude.
- [ ] `GeofenceVehicleState` stores organization, vehicle, geofence, last telemetry record, last timestamp, and `IsInside`.
- [ ] Event type constants include `GeofenceEntered` and `GeofenceExited`.
- [ ] State updates reject older telemetry timestamps.
- [ ] Domain validation rejects unsupported event types and default required IDs/timestamps.

**Verification:**
- [ ] Domain tests pass for event creation, state creation, state update, and out-of-order state rejection.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Domain/Geofences/*`
- `tests/Fleety.Domain.Tests/Geofences/*`

**Estimated scope:** Medium

## Task 2: Add application repository and processor contracts

**Description:** Define the ports the processor needs to read active geofences, load/update vehicle state, and append events.

**Acceptance criteria:**
- [ ] Contract can list active geofences for organization and vehicle group.
- [ ] Contract can get state by organization, vehicle, and geofence.
- [ ] Contract can add state and event records.
- [ ] Contract has an explicit save boundary.
- [ ] `IGeofenceProcessor` exposes `ApplyTelemetryAsync(TelemetryRecord, CancellationToken)`.

**Verification:**
- [ ] Application project builds.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Application/Geofences/*`

**Estimated scope:** Small

## Task 3: Add EF mapping, migration, and infrastructure repository

**Description:** Persist geofence events and per-vehicle/geofence states and implement the processing repository.

**Acceptance criteria:**
- [ ] `FleetyDbContext` maps `geofence_events` and `geofence_vehicle_states`.
- [ ] Event indexes support organization/geofence/time and organization/vehicle/time queries.
- [ ] State has a unique organization/vehicle/geofence key.
- [ ] Active geofence query joins geofence assignments to the vehicle's group.
- [ ] Repository is registered in infrastructure DI.
- [ ] EF migration is generated through `scripts/ef.ps1` if possible; if NuGet signature metadata blocks the EF CLI again, manual migration/snapshot edits are documented and verified by build/tests.

**Verification:**
- [ ] Infrastructure project builds.

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/*`
- `src/Fleety.Infrastructure/Geofences/*`
- `src/Fleety.Infrastructure/Composition/ServiceCollectionExtensions.cs`

**Estimated scope:** Medium

## Task 4: Implement geofence processor

**Description:** Evaluate telemetry against active circular geofences and persist state transitions/events.

**Acceptance criteria:**
- [ ] Processor ignores telemetry for vehicles with no active group-matched geofences.
- [ ] First observation creates state but no event.
- [ ] outside -> inside creates one entered event and updates state.
- [ ] inside -> outside creates one exited event and updates state.
- [ ] No event is created when state does not change.
- [ ] Older telemetry than current state is ignored.

**Verification:**
- [ ] Processing tests cover transition behavior.

**Dependencies:** Tasks 2-3

**Files likely touched:**
- `src/Fleety.Processing/Geofences/*`

**Estimated scope:** Medium

## Task 5: Add processing tests

**Description:** Add focused unit tests around geofence processing using in-memory repositories.

**Acceptance criteria:**
- [ ] Tests cover first outside, first inside, enter, exit, repeated inside/outside, inactive geofence ignored, unrelated group ignored, and out-of-order telemetry ignored.
- [ ] Tests use deterministic coordinates and radius values.
- [ ] Tests assert event type, source telemetry ID, timestamp, and coordinates.

**Verification:**
- [ ] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice23-processing\`

**Dependencies:** Task 4

**Files likely touched:**
- `tests/Fleety.Processing.Tests/Geofences/*`

**Estimated scope:** Medium

## Task 6: Wire geofence processing into ingestion

**Description:** Invoke the geofence processor for accepted HTTP telemetry after telemetry persistence, latest-state projection, and trip processing.

**Acceptance criteria:**
- [ ] `HttpTelemetryIngestionService` depends on `IGeofenceProcessor`.
- [ ] Accepted telemetry invokes geofence processing exactly once.
- [ ] Duplicate idempotency key path returns conflict before geofence processing.
- [ ] Program DI registers the processor.
- [ ] Existing ingestion tests are updated with a capturing/no-op geofence processor.

**Verification:**
- [ ] Existing ingestion E2E tests pass.

**Dependencies:** Tasks 2 and 4

**Files likely touched:**
- `src/Fleety.Ingestion/Http/HttpTelemetryIngestionService.cs`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/HttpTelemetryIngestionEndpointTests.cs`

**Estimated scope:** Medium

## Task 7: Add E2E ingestion tests for geofence processing

**Description:** Extend ingestion E2E coverage to prove accepted telemetry reaches geofence processing and duplicate telemetry does not.

**Acceptance criteria:**
- [ ] Accepted telemetry test asserts `IGeofenceProcessor` receives the persisted telemetry record.
- [ ] Duplicate idempotency key test asserts no geofence processing call.
- [ ] Existing trip/latest-state/live-update assertions remain intact.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice23-e2e\`

**Dependencies:** Task 6

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Api/HttpTelemetryIngestionEndpointTests.cs`

**Estimated scope:** Small

## Task 8: Update docs, project memory, and todo

**Description:** Record that geofence entry/exit event processing is implemented and clarify what remains deferred.

**Acceptance criteria:**
- [ ] `context.md` notes geofence event/state persistence and ingestion integration.
- [ ] `docs/architecture-context.md` records processing boundaries and persistence tables.
- [ ] `docs/next-iteration-context.md` records Slice 23 completion and next focus.
- [ ] `docs/user-manual.md` notes geofence events are generated from accepted telemetry but not yet exposed in UI/API/export if no read endpoint is added.
- [ ] `tasks/slice-23-todo.md` is checked off as work progresses.

**Verification:**
- [ ] Docs do not claim alerts, CSV export, event UI/API, or map rendering are implemented.

**Dependencies:** Tasks 1-7

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-23-todo.md`

**Estimated scope:** Small

## Task 9: Run final verification

**Description:** Run focused processing/E2E tests, Release build, and full Release suite with slice-specific artifact paths.

**Acceptance criteria:**
- [ ] Focused processing tests pass.
- [ ] Focused E2E ingestion tests pass.
- [ ] Release build succeeds with zero warnings.
- [ ] Full Release test suite passes.
- [ ] EF migration generation limitations, if any, are documented in final handoff.

**Verification:**
- [ ] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice23-processing\`
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice23-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice23\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice23\`

**Dependencies:** Tasks 1-8

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| GPS noise causes rapid enter/exit events near boundaries. | Medium | This slice only suppresses duplicate same-state events; document hysteresis/noise windows as later work. |
| First observation semantics are product-sensitive. | Medium | Use no-event first observation to avoid false historical enter/exit on startup; document it clearly. |
| Vehicle group lookup adds repository complexity. | Medium | Query active geofences by the vehicle's current group through existing vehicle assignment/fleet data; keep scope to active geofence assignments. |
| Out-of-order telemetry could rewrite current geofence state. | High | Store last timestamp on state and ignore older telemetry. |
| EF migration tooling may still be blocked by NuGet signature metadata. | Medium | Try canonical EF script first; if blocked, manually add migration/snapshot and verify with build/tests as in Slice 22. |
| Ingestion pipeline grows too coupled. | Medium | Use `IGeofenceProcessor` port like `ITripProcessor`; keep geofence logic outside ingestion service. |

## Open Questions

- Should first observation inside a geofence emit `GeofenceEntered`, or only establish baseline state? This plan chooses baseline-only to avoid false events.
- Should GPS noise suppression use hysteresis radius or minimum dwell time in the next slice?
- Should `/api/geofence-events` read APIs be Slice 24, or should live-map geofence rendering come first?
- Should geofence event processing publish SignalR updates later, or only persist event history until alert/UI slices?

## Parallelization Opportunities

- Domain/event-state tests and processor tests can be drafted once event/state contracts are named.
- Persistence mapping and processor implementation are sequential because the processor depends on repository shape.
- Ingestion E2E updates can proceed after the `IGeofenceProcessor` interface is introduced.
- Docs can be updated after final event semantics are confirmed by tests.
