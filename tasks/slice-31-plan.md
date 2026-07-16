# Slice 31 Plan: Realtime Geofence Event Publishing

## Overview

Publish geofence entry/exit events to live tracking clients in realtime. Geofence events are already persisted from accepted telemetry and can be reviewed later through `/geofence-events`; this slice adds immediate SignalR delivery and a lightweight `/live` event feed so dispatchers can see boundary transitions as they happen. It should reuse the existing `/hubs/live-tracking` authorization and group model.

## Scope

- Add a geofence event realtime message contract.
- Add an application publisher interface and null implementation for geofence events.
- Publish geofence entered/exited events after they are persisted during telemetry ingestion.
- Send messages to organization, vehicle group, and vehicle hub groups using existing `LiveTrackingGroups`.
- Extend the browser live tracking SignalR client to receive geofence events.
- Add a compact recent geofence event feed on `/live`.
- Keep `/geofence-events` history APIs/UI unchanged.
- Add tests for publishing groups, hub/client contract wiring, and `/live` UI smoke coverage.
- Update docs and project memory.

## Out of Scope

- Alert rules, alert persistence, acknowledgement, assignment, notes, or resolution workflows.
- GPS-noise hysteresis or boundary debounce.
- Geofence schedule evaluation.
- Push notifications, email, SMS, or web notifications.
- A dedicated geofence-event SignalR hub.
- Changes to geofence event history filtering/export semantics.
- New database tables or migrations.

## Architecture Decisions

- Reuse `/hubs/live-tracking` instead of adding a new hub. Live clients already subscribe by organization, vehicle group, or vehicle, which matches geofence-event authorization boundaries.
- Add a separate `GeofenceEventOccurred` message contract instead of overloading `VehicleStateUpdated`.
- Add `IGeofenceEventPublisher` in the application layer, with `NullGeofenceEventPublisher` for tests/defaults and `SignalRGeofenceEventPublisher` in Web.
- Preserve existing `IGeofenceProcessor.ApplyTelemetryAsync` behavior where possible, but allow it to return created events if that is the cleanest way to publish only after successful persistence.
- Publish only transition events that were persisted. First-observation state initialization should not publish anything.
- Include enough context in the realtime message for the `/live` feed without forcing an immediate extra API call: organization, vehicle, vehicle group, geofence, event type, timestamp, telemetry id, and coordinates.
- Keep stored event history as the durable source of truth; realtime delivery is best-effort.

## Task List

### Phase 1: Application Realtime Contract

- [ ] Task 1: Add geofence event realtime DTO and publisher interface
- [ ] Task 2: Adapt geofence processing to expose persisted transition events
- [ ] Task 3: Publish geofence events from telemetry ingestion after persistence

### Checkpoint: Processing Contract

- [ ] First geofence observation still creates state without events.
- [ ] Circle and polygon transitions still persist entered/exited rows.
- [ ] Only persisted transition events are passed to the publisher.
- [ ] Existing ingestion behavior and vehicle-state publishing are unchanged.

### Phase 2: SignalR Publisher

- [ ] Task 4: Add `SignalRGeofenceEventPublisher`
- [ ] Task 5: Register publisher in Web composition
- [ ] Task 6: Add realtime publisher tests

### Checkpoint: Server Realtime

- [ ] Publisher sends `GeofenceEventOccurred` to organization, vehicle group, and vehicle groups.
- [ ] Message shape includes all UI-required fields.
- [ ] Restricted users remain protected by existing hub group subscription rules.

### Phase 3: Live UI Event Feed

- [ ] Task 7: Extend browser SignalR client for geofence events
- [ ] Task 8: Add recent geofence event feed to `/live`
- [ ] Task 9: Add live UI smoke coverage

### Checkpoint: UI

- [ ] `/live` subscribes once and receives both vehicle state and geofence event messages.
- [ ] Recent geofence events appear without a page refresh.
- [ ] Feed is bounded so long-running sessions do not grow unbounded.
- [ ] Empty state is clear when no events have arrived.

### Phase 4: Docs and Verification

- [ ] Task 10: Update docs and project memory
- [ ] Task 11: Run final verification and runtime smoke checks

### Checkpoint: Complete

- [ ] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice31-processing\`
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice31-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice31\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice31\`
- [ ] Runtime smoke confirms signed-in `/live` returns `200`, live SignalR JS module is served, and geofence event feed markup is present.

## Detailed Tasks

## Task 1: Add geofence event realtime DTO and publisher interface

**Description:** Introduce an application-layer realtime contract for geofence event notifications, mirroring the existing vehicle-state update contract.

**Acceptance criteria:**
- [ ] `GeofenceEventOccurred` includes organization, vehicle, vehicle group, geofence, event type, occurred timestamp, source telemetry record, latitude, and longitude.
- [ ] `IGeofenceEventPublisher` exposes a publish method for one or more created events.
- [ ] `NullGeofenceEventPublisher` is available for tests and non-realtime contexts.
- [ ] Contract does not reference SignalR or Web types.

**Verification:**
- [ ] Application project builds.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Application/Geofences/GeofenceRealtimeDtos.cs`

**Estimated scope:** Small

## Task 2: Adapt geofence processing to expose persisted transition events

**Description:** Let geofence processing report which transition events it created while preserving existing state/event persistence behavior.

**Acceptance criteria:**
- [ ] First-observation state initialization returns no realtime events.
- [ ] Outside-to-inside returns a `GeofenceEntered` event.
- [ ] Inside-to-outside returns a `GeofenceExited` event.
- [ ] Repeated same-state and out-of-order telemetry return no events.
- [ ] Circle and polygon behavior remains covered.

**Verification:**
- [ ] Processing tests pass.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Application/Geofences/IGeofenceProcessor.cs`
- `src/Fleety.Processing/Geofences/GeofenceProcessor.cs`
- `tests/Fleety.Processing.Tests/Geofences/GeofenceProcessorTests.cs`

**Estimated scope:** Medium

## Task 3: Publish geofence events from telemetry ingestion after persistence

**Description:** Wire telemetry ingestion so persisted geofence events are published after processing completes.

**Acceptance criteria:**
- [ ] Ingestion publishes geofence events after `GeofenceProcessor` saves changes.
- [ ] Ingestion still publishes `VehicleStateUpdated` as before.
- [ ] Duplicate telemetry and rejected telemetry do not publish geofence events.
- [ ] Existing ingestion tests continue to pass with updated fakes.

**Verification:**
- [ ] E2E ingestion tests pass.

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `src/Fleety.Ingestion/Http/HttpTelemetryIngestionService.cs`
- `tests/Fleety.E2E.Tests/Api/HttpTelemetryIngestionEndpointTests.cs`

**Estimated scope:** Medium

## Task 4: Add `SignalRGeofenceEventPublisher`

**Description:** Implement the Web adapter that sends geofence event messages through the existing live tracking hub.

**Acceptance criteria:**
- [ ] Publisher sends method name `GeofenceEventOccurred`.
- [ ] Publisher targets organization, vehicle group, and vehicle hub groups.
- [ ] Publisher can enrich event messages with vehicle group context needed for authorization groups.
- [ ] Missing context is handled explicitly, not silently ignored.

**Verification:**
- [ ] Realtime unit/E2E test asserts group names and message payload.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Realtime/SignalRGeofenceEventPublisher.cs`
- `tests/Fleety.E2E.Tests/Realtime/LiveTrackingRealtimeTests.cs`

**Estimated scope:** Medium

## Task 5: Register publisher in Web composition

**Description:** Replace the null geofence event publisher with the SignalR implementation in the web host.

**Acceptance criteria:**
- [ ] `Program.cs` registers `IGeofenceEventPublisher`.
- [ ] Tests can still replace the publisher with fakes.
- [ ] No duplicate publisher registrations are introduced.

**Verification:**
- [ ] Web project builds.

**Dependencies:** Task 4

**Files likely touched:**
- `src/Fleety.Web/Program.cs`

**Estimated scope:** Small

## Task 6: Add realtime publisher tests

**Description:** Extend the existing realtime test suite for geofence event publishing and authorization group targeting.

**Acceptance criteria:**
- [ ] Test verifies deterministic hub method name.
- [ ] Test verifies organization/group/vehicle group targeting.
- [ ] Test verifies payload fields for entered/exited events.
- [ ] Existing `VehicleStateUpdated` realtime tests remain unchanged.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice31-e2e\`

**Dependencies:** Tasks 4-5

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Realtime/LiveTrackingRealtimeTests.cs`

**Estimated scope:** Small

## Task 7: Extend browser SignalR client for geofence events

**Description:** Update the collocated `/live` JavaScript client to listen for geofence event messages and call back into Blazor.

**Acceptance criteria:**
- [ ] JS listens for `GeofenceEventOccurred`.
- [ ] JS invokes `[JSInvokable] OnGeofenceEventOccurred`.
- [ ] Existing vehicle-state update and reconnect behavior remains unchanged.
- [ ] Disposal still stops the single live hub connection.

**Verification:**
- [ ] Web project builds.
- [ ] Static review confirms a single hub connection handles both methods.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/LiveTracking.razor.js`
- `src/Fleety.Web/Components/Pages/LiveTracking.razor`

**Estimated scope:** Small

## Task 8: Add recent geofence event feed to `/live`

**Description:** Show a bounded list of recent realtime geofence events on the live tracking page.

**Acceptance criteria:**
- [ ] `/live` renders a recent geofence events region.
- [ ] New realtime events are prepended.
- [ ] Feed is bounded, recommended maximum 20 events.
- [ ] Empty state is shown before events arrive.
- [ ] Event display includes event type, geofence name/category, vehicle plate if available, timestamp, and coordinates.

**Verification:**
- [ ] UI smoke test finds the feed region and empty state.

**Dependencies:** Task 7

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/LiveTracking.razor`
- `src/Fleety.Web/wwwroot/app.css`
- Optional: `src/Fleety.Web/Components/LiveTracking/LiveGeofenceEventList.razor`

**Estimated scope:** Medium

## Task 9: Add live UI smoke coverage

**Description:** Extend server-rendered UI smoke tests for the new `/live` geofence event feed.

**Acceptance criteria:**
- [ ] Authenticated `/live` smoke test asserts feed heading/region.
- [ ] Existing live map, filters, connection status, and geofence toggle assertions remain.
- [ ] Test does not require browser SignalR execution.

**Verification:**
- [ ] Focused E2E tests pass.

**Dependencies:** Task 8

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small

## Task 10: Update docs and project memory

**Description:** Record realtime geofence event publishing and clarify that alert workflow and hysteresis remain deferred.

**Acceptance criteria:**
- [ ] `context.md` records Slice 31 completion.
- [ ] `docs/architecture-context.md` records geofence event realtime publishing.
- [ ] `docs/next-iteration-context.md` points next focus to alerts or hysteresis.
- [ ] `docs/user-manual.md` explains live geofence event feed behavior.
- [ ] `tasks/slice-31-todo.md` is updated as work progresses.

**Verification:**
- [ ] Docs are internally consistent: realtime events implemented, alerts/hysteresis deferred.

**Dependencies:** Tasks 1-9

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-31-todo.md`

**Estimated scope:** Small

## Task 11: Run final verification and runtime smoke checks

**Description:** Run focused processing/E2E tests, Release build/tests, and lightweight runtime checks.

**Acceptance criteria:**
- [ ] Processing tests pass.
- [ ] E2E tests pass.
- [ ] Release build succeeds with zero warnings.
- [ ] Release suite passes.
- [ ] Signed-in `/live` returns `200`.
- [ ] `LiveTracking.razor.js` is served.

**Verification:**
- [ ] `dotnet test tests/Fleety.Processing.Tests/Fleety.Processing.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice31-processing\`
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice31-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice31\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice31\`

**Dependencies:** Tasks 1-10

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Publishing before persistence creates phantom realtime events. | High | Publish only after processor save succeeds and return/publish the exact created events. |
| Restricted users receive unauthorized events. | High | Reuse existing live hub group subscription rules and publish to organization, group, and vehicle groups only. |
| Event message lacks vehicle group context. | Medium | Enrich through the live tracking repository or geofence processing query before publishing. |
| Live page becomes noisy during boundary churn. | Medium | Bound the feed to the latest 20 events; defer hysteresis/debounce to a dedicated slice. |
| Interface change ripples through tests. | Medium | Update fakes with null/empty return behavior and keep task scoped. |

## Open Questions

- Should the live feed preload recent stored geofence events on page load, or only show events received after connection? Recommended for Slice 31: realtime-only feed; preload can follow if users need it.
- Should geofence events be published on the same live hub or a dedicated event hub? Recommended: same hub, because authorization groups already match.
- Should alert creation be triggered in the same slice? Recommended: no; alert rules need separate persistence, state, and acknowledgement workflow.

## Parallelization Opportunities

- Browser client/feed work can start after the message contract is named.
- Publisher tests can be written once the message payload is defined.
- Docs can proceed after method names and UI labels are final.
