# Slice 09 Plan: SignalR Updates to Live Map

## Overview

Connect the `/live` Blazor page to the existing `/hubs/live-tracking` SignalR hub so accepted telemetry updates the vehicle list, status summary, map marker, and selected vehicle detail without a page refresh. The server-side hub, authorization, and publisher already exist; this slice focuses on a browser/client connection, page-state update rules, connection visibility, and focused smoke/integration coverage.

## Current Inputs

- `/hubs/live-tracking` exists and requires an authenticated user.
- Hub methods include `SubscribeOrganization`, `UnsubscribeOrganization`, `SubscribeVehicleGroup`, and `SubscribeVehicle`.
- Publisher sends `VehicleStateUpdated` with `OrganizationId`, `VehicleId`, `VehicleGroupId`, status, coordinates, speed, heading, ignition, timestamps, and stale flag.
- `/live` owns page state in `LiveTracking.razor` and passes filtered vehicles/detail/trail into child components.
- `LiveMap.razor` already updates marker/trail layers when its parameters change.

## In Scope

- Add browser SignalR client loading through a collocated JS module.
- Add a `/live` realtime client lifecycle in Blazor Server.
- Subscribe to organization updates after initial load.
- Handle `VehicleStateUpdated` messages by updating the matching vehicle summary in page state.
- Update selected vehicle detail when its vehicle receives a state update.
- Refresh selected trail after a selected-vehicle update, with throttling/debounce if needed.
- Show connection state in the `/live` page.
- Handle reconnect/retry and cleanup on dispose.
- Add tests for payload application logic and UI smoke coverage for connection-state surface.

## Out of Scope

- Server hub authorization changes.
- Publisher payload shape changes unless a client gap is found.
- Real-time trail streaming as a separate event type.
- Map clustering/performance tuning for 1,000 vehicles.
- Manual production tile provider decisions.

## Architecture Decisions

- Keep realtime state ownership in `LiveTracking.razor` or a small page-local helper. Avoid a global client-side state store.
- Use the SignalR browser client from collocated `LiveTracking.razor.js`. A .NET `HubConnection` in a Blazor Server component originates from the server and does not automatically carry the browser auth cookie to the protected hub.
- Subscribe organization-wide first; existing server authorization narrows restricted users to their vehicle groups.
- Apply updates immutably enough for Blazor to rerender: replace the matching `LiveVehicleSummaryDto` instance in the `vehicles` list and call `InvokeAsync(StateHasChanged)` from hub callbacks.
- For selected vehicle detail, either apply the update fields directly or reload detail/trail through `LiveTrackingService`. Prefer reloading selected detail/trail for correctness because the hub payload does not include driver/device metadata.
- Display a compact connection pill in the page header with states such as `Connecting`, `Live`, `Reconnecting`, `Offline`.

## Dependency Graph

```text
SignalR client package
    |
    |-- typed update handler/page helper
    |       |
    |       |-- LiveTracking.razor connection lifecycle
    |       |-- summary/list/map/detail state refresh
    |
    |-- UI connection state
            |
            |-- smoke tests and docs
```

## Implementation Order

1. Add collocated browser SignalR interop for `Fleety.Web`.
2. Extract or add a small update-application helper for `VehicleStateUpdated` -> `LiveVehicleSummaryDto`.
3. Wire `LiveTracking.razor` to create/start/dispose the hub connection.
4. Subscribe to organization updates and render connection state.
5. Update visible fleet state and selected vehicle detail/trail on updates.
6. Add tests for update application and `/live` connection-state markup.
7. Run build/tests and attempt local runtime verification.
8. Update docs and task state.

## Risks and Mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| SignalR browser CDN access fails during manual checks | Medium | Keep automated tests focused on server-render/update helper behavior; surface offline connection state if script load fails. |
| Hub callbacks race with filter/selection changes | Medium | Marshal all callback updates through `InvokeAsync`; check current selected/filter state before mutating detail/trail. |
| Refreshing trail on every telemetry update is noisy | Medium | Refresh only for selected vehicle and cap trail to existing limit; add debounce if repeated updates become an issue. |
| Connection retries create duplicate subscriptions | Medium | Subscribe only after start/reconnected events; cleanup on dispose. |
| Runtime browser verification remains blocked by local DPAPI/request environment | Medium | Keep automated WebApplicationFactory and hub tests green; record manual blocker precisely. |

## Verification Strategy

- Build:
  - `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice09\`
- Focused tests:
  - `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice09\`
- Full tests:
  - `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice09\`
- Manual/runtime:
  - Start PostgreSQL and apply migrations.
  - Start app, bootstrap/sign in, open `/live`.
  - Post telemetry for an assigned device.
  - Confirm marker/list/detail update without page refresh and connection state remains live.

## Completion Criteria

- `/live` connects to `/hubs/live-tracking` after initial load.
- Page subscribes to authorized fleet updates.
- `VehicleStateUpdated` changes list/status/map marker state without refresh.
- Selected vehicle detail refreshes when its vehicle updates.
- Connection loss/reconnect state is visible.
- Build and tests pass.
- Docs identify final Phase 1 verification as the next target.
