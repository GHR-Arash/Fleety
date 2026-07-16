# Slice 06 Plan: SignalR Live Tracking Hub

## Overview

Add the realtime delivery layer for live tracking. Accepted telemetry should publish a `VehicleStateUpdated` message to authorized SignalR clients after the latest vehicle state projection is updated. This slice does not build the live map UI; it creates the hub, subscription model, publisher abstraction, and tests needed for the UI to consume updates in the next slice.

## Scope

- Add a SignalR hub at `/hubs/live-tracking`.
- Define the `VehicleStateUpdated` message contract.
- Add a publisher abstraction used by ingestion/processing after latest state changes.
- Support subscriptions by organization fleet, vehicle group, and vehicle.
- Enforce organization and vehicle-group authorization for hub connections and subscriptions.
- Wire accepted HTTP telemetry to publish a live update after state projection succeeds.
- Add automated tests for authorization, subscription group naming, and telemetry-to-publish behavior.

## Non-Goals

- No browser live map UI.
- No MapLibre integration.
- No client-side SignalR JavaScript.
- No offline background timer publishing yet.
- No Redis backplane or distributed SignalR scale-out.
- No MQTT ingestion.

## Architecture Decisions

- Keep SignalR-specific code in `Fleety.Web`; application and processing should depend on a small publisher interface rather than `IHubContext` directly.
- Publish from the ingestion flow after `ILatestVehicleStateProcessor.ApplyTelemetryAsync` returns the projected state.
- Use the existing live tracking DTO shape where practical so API reads and realtime updates stay aligned.
- Use deterministic hub group names:
  - organization: `org:{organizationId}`
  - vehicle group: `org:{organizationId}:group:{vehicleGroupId}`
  - vehicle: `org:{organizationId}:vehicle:{vehicleId}`
- Hub subscription methods validate requested group/vehicle access before adding the connection to a SignalR group.
- In Phase 1, vehicle-group authorization is based on `ICurrentOrganizationContext.VehicleGroupIds`: empty means full organization access; non-empty narrows access.

## Proposed Hub Contract

Route:

```text
/hubs/live-tracking
```

Client receives:

```text
VehicleStateUpdated
```

Payload:

- vehicle ID
- organization ID
- vehicle group ID
- status
- latitude/longitude
- speed/heading/ignition
- device timestamp
- received timestamp
- updated timestamp
- stale flag

Server methods:

- `SubscribeOrganization()`
- `SubscribeVehicleGroup(Guid vehicleGroupId)`
- `SubscribeVehicle(Guid vehicleId)`
- `UnsubscribeOrganization()`
- `UnsubscribeVehicleGroup(Guid vehicleGroupId)`
- `UnsubscribeVehicle(Guid vehicleId)`

## Implementation Order

1. Define realtime contracts and publisher interface.
2. Add group-name helper and authorization helper tests.
3. Implement `LiveTrackingHub`.
4. Implement SignalR publisher with `IHubContext<LiveTrackingHub>`.
5. Wire publisher into HTTP telemetry ingestion after latest state projection.
6. Add E2E/integration tests for hub auth and ingestion publish behavior.
7. Run verification and update docs/task tracking.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|---|---:|---|
| Hub authorization leaks cross-group updates | High | Centralize group access checks and test restricted group claims. |
| Publishing before DB commit produces phantom updates | Medium | Publish only after telemetry and latest state saves complete. |
| SignalR tests become brittle | Medium | Unit test group naming/publisher mapping; keep hub integration tests narrow. |
| Message shape diverges from live APIs | Medium | Reuse existing live tracking field names and document the message contract. |
| Publisher failure breaks ingestion unexpectedly | Medium | Decide explicitly during implementation whether publish failure should fail ingestion or be logged; default plan is to fail visibly in Phase 1. |

## Verification Strategy

- Unit tests for group names, access decisions, and publisher payload mapping.
- E2E tests for unauthenticated hub rejection and authorized subscription method behavior where feasible.
- Ingestion test proving accepted telemetry invokes the publisher once and duplicate idempotency does not publish.
- Runtime manual check: connect a SignalR client, subscribe, post telemetry, observe `VehicleStateUpdated`.
- Full solution verification:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice06\
dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice06\
```

## Checkpoint: Slice 06 Complete

- `/hubs/live-tracking` exists and requires authentication.
- Authorized clients can subscribe by organization, vehicle group, or vehicle.
- Unauthorized group/vehicle subscriptions are rejected.
- Accepted telemetry publishes `VehicleStateUpdated`.
- Duplicate telemetry does not publish another update.
- Docs and project context name live tracking UI shell as the next target.
