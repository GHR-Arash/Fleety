# Slice 36 Plan: Geofence Boundary Debounce

## Overview

Reduce noisy geofence entry/exit history caused by GPS jitter near circle and polygon boundaries. The slice adds persistent pending-transition state to geofence vehicle state so a vehicle must remain in the changed inside/outside state for a configured debounce window before a `GeofenceEntered` or `GeofenceExited` event is persisted, published, and forwarded into alert creation.

## Goals

- Suppress rapid inside/outside flapping at geofence boundaries before event rows are created.
- Preserve first-observation behavior: create state, do not emit an event.
- Preserve out-of-order behavior: older telemetry must not mutate geofence state or pending transition state.
- Apply the same debounce semantics to circle and polygon geofences.
- Keep accepted telemetry, latest vehicle state, trips, realtime publishing, and alert rule evaluation behavior unchanged except for receiving fewer geofence events.

## Non-Goals

- Per-geofence debounce configuration in the UI or APIs.
- Distance-based circle buffer/hysteresis separate from transition debounce.
- Reprocessing historical geofence events.
- Alert suppression changes.
- Notification delivery, alert assignment, notes, escalation, or schedules.

## Architecture Decisions

- Add persistent pending transition fields to `GeofenceVehicleState`, because debounce decisions must survive process restarts and span multiple telemetry records.
- Use an application-wide processing option for the initial debounce window, with a conservative default such as 60 seconds.
- When telemetry first disagrees with the stable `IsInside` state, record a pending candidate state and timestamp but do not emit an event.
- If later telemetry returns to the stable state before the debounce window elapses, clear the pending candidate without emitting an event.
- If later telemetry remains in the pending candidate state after the debounce window elapses, commit the stable `IsInside` change and emit one event using the confirming telemetry record and timestamp.
- A debounce window of `0` should preserve the pre-Slice-36 immediate transition behavior for tests or future operators that need it.

## Task List

### Phase 1: Domain State and Options

#### Task 1: Add pending transition state to geofence vehicle state

**Description:** Extend `GeofenceVehicleState` with nullable pending transition fields and domain methods that start, clear, and confirm candidate inside/outside transitions.

**Acceptance criteria:**
- [ ] State records can represent no pending transition.
- [ ] State records can represent a pending candidate inside/outside value and first observed timestamp.
- [ ] Applying same-state telemetry clears stale pending transition state.
- [ ] Applying newer telemetry still updates last telemetry metadata without emitting events directly from the domain type.

**Verification:**
- [ ] Domain tests cover initial state, pending start, pending clear, pending confirmation eligibility, and out-of-order rejection.

**Dependencies:** None.

**Files likely touched:**
- `src/Fleety.Domain/Geofences/GeofenceVehicleState.cs`
- `tests/Fleety.Domain.Tests/Geofences/*`

**Estimated scope:** Medium.

#### Task 2: Add geofence processing debounce options

**Description:** Introduce `GeofenceProcessingOptions` with `TransitionDebounceSeconds`, default it in processing/web composition, and make `GeofenceProcessor` consume the option.

**Acceptance criteria:**
- [ ] Default debounce window is defined in one place.
- [ ] Tests can configure the debounce window without changing production defaults.
- [ ] A zero-second debounce window is supported.

**Verification:**
- [ ] Processing tests can instantiate `GeofenceProcessor` with custom options.
- [ ] Existing dependency injection still resolves `IGeofenceProcessor`.

**Dependencies:** None.

**Files likely touched:**
- `src/Fleety.Processing/Geofences/GeofenceProcessingOptions.cs`
- `src/Fleety.Processing/Geofences/GeofenceProcessor.cs`
- `src/Fleety.Web/Program.cs` or composition extension
- `tests/Fleety.Processing.Tests/Geofences/GeofenceProcessorTests.cs`

**Estimated scope:** Small.

### Phase 2: Persistence

#### Task 3: Persist pending transition fields

**Description:** Map pending transition fields for `GeofenceVehicleState` and add an EF migration for the new nullable columns.

**Acceptance criteria:**
- [ ] `fleety.geofence_vehicle_states` includes nullable pending state fields.
- [ ] Existing rows remain valid with no pending transition.
- [ ] EF model snapshot reflects the new columns.

**Verification:**
- [ ] Migration is generated or manually added as `AddGeofenceVehicleStateDebounce`.
- [ ] Infrastructure tests cover storing and loading pending transition state.

**Dependencies:** Task 1.

**Files likely touched:**
- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/*AddGeofenceVehicleStateDebounce*`
- `tests/Fleety.Infrastructure.Tests/Geofences/*`

**Estimated scope:** Medium.

### Phase 3: Processing Behavior

#### Task 4: Apply debounce in `GeofenceProcessor`

**Description:** Update transition handling so changed raw inside/outside values create or maintain pending candidates, and only confirmed candidates emit geofence events.

**Acceptance criteria:**
- [ ] First observation still creates state without an event.
- [ ] Immediate boundary flip starts pending transition and emits no event when debounce is non-zero.
- [ ] Returning to the stable state before the debounce window clears the pending transition and emits no event.
- [ ] Remaining in the candidate state through the debounce window emits exactly one entered/exited event.
- [ ] A zero-second debounce window emits transitions immediately.
- [ ] Out-of-order telemetry does not mutate stable or pending state.

**Verification:**
- [ ] Processing tests cover circle enter debounce, circle exit debounce, polygon debounce, pending clear, zero-window compatibility, and out-of-order handling.

**Dependencies:** Tasks 1-3.

**Files likely touched:**
- `src/Fleety.Processing/Geofences/GeofenceProcessor.cs`
- `tests/Fleety.Processing.Tests/Geofences/GeofenceProcessorTests.cs`

**Estimated scope:** Medium.

### Checkpoint: Core Debounce

- [ ] Domain focused tests pass.
- [ ] Infrastructure focused tests pass.
- [ ] Processing focused tests pass.
- [ ] Existing geofence event and alert tests that expect transitions are updated to account for debounce or use zero-second options.

### Phase 4: Integration Coverage

#### Task 5: Verify ingestion-to-events-to-alerts behavior

**Description:** Add or update E2E coverage so accepted telemetry near a boundary does not create geofence event rows, realtime events, or alerts until the debounce window is satisfied.

**Acceptance criteria:**
- [ ] Ingestion path persists pending geofence state without creating an event on the first changed sample.
- [ ] Confirming telemetry after the debounce window creates one event.
- [ ] Rule-driven geofence alert creation still occurs after the confirmed event.
- [ ] Realtime `GeofenceEventOccurred` remains driven only by persisted events.

**Verification:**
- [ ] E2E tests cover debounced no-event and confirmed-event paths.

**Dependencies:** Task 4.

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Api/HttpTelemetryIngestionEndpointTests.cs`
- `tests/Fleety.E2E.Tests/Api/GeofenceEventsEndpointTests.cs`
- `tests/Fleety.E2E.Tests/Api/AlertsEndpointTests.cs`

**Estimated scope:** Medium.

### Phase 5: Documentation and Verification

#### Task 6: Update docs and project memory

**Description:** Document current geofence debounce behavior and record Slice 36 verification evidence.

**Acceptance criteria:**
- [ ] `docs/user-manual.md` explains that geofence entry/exit events are confirmed after a debounce window.
- [ ] `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `context.md` no longer list GPS-noise geofence debounce as deferred.
- [ ] `tasks/slice-36-todo.md` records final verification.

**Verification:**
- [ ] Release build passes.
- [ ] Full Release suite passes.

**Dependencies:** Tasks 1-5.

**Files likely touched:**
- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/slice-36-todo.md`

**Estimated scope:** Small.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Delayed geofence events may surprise users | Medium | Document debounce behavior and use a modest default window. |
| Existing tests assume immediate transitions | Medium | Configure zero-second debounce in tests where immediate transition behavior is the subject, and add new debounce-specific tests. |
| Pending state can become stale if telemetry stops after a boundary crossing | Medium | Keep stable state unchanged until confirmation; no event is safer than a false event. Future UI can expose pending state if needed. |
| EF translation issues with value-object fields | Medium | Keep repository queries close to existing patterns and verify with relational infrastructure tests. |
| Debounce semantics for polygons near edges may be ambiguous | Low | Apply the same raw inside/outside candidate timing as circles; defer geometry-specific buffers. |

## Verification Plan

```powershell
dotnet test tests\Fleety.Domain.Tests\Fleety.Domain.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice36-domain\
dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice36-infra\
dotnet test tests\Fleety.Processing.Tests\Fleety.Processing.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice36-processing\
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice36-e2e\
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice36\
dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice36\
```

## Open Questions

- Default debounce duration: plan assumes 60 seconds. Confirm before implementation if a different operational default is preferred.
- Should future per-geofence debounce configuration be a geofence property or alert-rule property? This slice intentionally keeps it global.
