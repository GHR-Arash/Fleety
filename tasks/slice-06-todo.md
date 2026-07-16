# Slice 06 Todo: SignalR Live Tracking Hub

## Task 1: Define Realtime Message and Publisher Contracts

**Description:** Add the public message contract and application-facing publisher abstraction for live state updates.

**Acceptance criteria:**

- [x] `VehicleStateUpdated` includes organization ID, vehicle ID, vehicle group ID, status, location, speed, heading, ignition, device timestamp, received timestamp, updated timestamp, and stale flag.
- [x] Publisher interface accepts the projected latest vehicle state and cancellation token.
- [x] Publisher contract is independent of SignalR implementation details.
- [x] Message field names align with live tracking API DTO naming.

**Verification:**

- [x] Application/Web projects build.
- [x] Tests can fake the publisher without referencing SignalR.

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Application/LiveTracking/**`
- `src/Fleety.Web/Realtime/**`
- `tests/Fleety.Application.Tests/**`

**Estimated scope:** Small.

## Task 2: Add Hub Group Naming and Access Helpers

**Description:** Centralize SignalR group names and access checks so subscription and publishing use the same rules.

**Acceptance criteria:**

- [x] Organization group name is deterministic: `org:{organizationId}`.
- [x] Vehicle group group-name is deterministic: `org:{organizationId}:group:{vehicleGroupId}`.
- [x] Vehicle group-name is deterministic: `org:{organizationId}:vehicle:{vehicleId}`.
- [x] Access helper allows full organization access when `VehicleGroupIds` is empty.
- [x] Access helper rejects restricted users for vehicle groups outside their claims.

**Verification:**

- [x] Unit tests cover all group-name formats.
- [x] Unit tests cover unrestricted and restricted group access.

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Web/Realtime/**`
- `tests/Fleety.E2E.Tests/Realtime/**` or `tests/Fleety.Application.Tests/**`

**Estimated scope:** Small.

## Task 3: Implement Live Tracking Hub

**Description:** Add the authenticated SignalR hub and subscription methods for organization, vehicle group, and vehicle updates.

**Acceptance criteria:**

- [x] `/hubs/live-tracking` is mapped in `Program.cs`.
- [x] Hub requires authenticated users.
- [x] `SubscribeOrganization` adds the connection to the current organization group.
- [x] `SubscribeVehicleGroup` checks vehicle-group access before adding the connection.
- [x] `SubscribeVehicle` checks that the vehicle is in the current organization and allowed vehicle group before adding the connection.
- [x] Matching unsubscribe methods remove the connection from the same groups.

**Verification:**

- [x] E2E/integration tests cover unauthenticated hub rejection.
- [x] Tests cover restricted group subscription rejection.
- [x] Build passes.

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Web/Realtime/LiveTrackingHub.cs`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 4: Implement SignalR Publisher

**Description:** Add the concrete publisher that maps latest state to `VehicleStateUpdated` and broadcasts to organization, vehicle group, and vehicle groups.

**Acceptance criteria:**

- [x] Publisher sends `VehicleStateUpdated` to the organization group.
- [x] Publisher sends `VehicleStateUpdated` to the vehicle group group.
- [x] Publisher sends `VehicleStateUpdated` to the vehicle group.
- [x] Payload includes the projected state returned by latest state processing.
- [x] Publisher is registered in DI.

**Verification:**

- [x] Unit tests cover payload mapping.
- [x] Tests verify the expected three group names are targeted.

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Web/Realtime/**`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 5: Wire Accepted Telemetry to Publish Updates

**Description:** Invoke the live state publisher after accepted telemetry is persisted and latest state processing completes.

**Acceptance criteria:**

- [x] Accepted telemetry publishes exactly one live update.
- [x] Duplicate idempotency conflicts do not publish.
- [x] Invalid/unauthorized/unassigned telemetry does not publish.
- [x] Publishing uses the latest state returned by `ApplyTelemetryAsync`.
- [x] Publish failures are visible and covered by a test or explicit documented behavior.

**Verification:**

- [x] Ingestion/E2E tests prove valid telemetry publishes.
- [x] Tests prove duplicate idempotency does not publish.

**Dependencies:** Task 4.

**Files likely touched:**

- `src/Fleety.Ingestion/**`
- `src/Fleety.Application/LiveTracking/**`
- `tests/Fleety.Ingestion.Tests/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 6: Add End-to-End SignalR Coverage

**Description:** Prove a real authenticated SignalR client can subscribe and receive `VehicleStateUpdated` after telemetry ingestion.

**Acceptance criteria:**

- [x] Authenticated test client negotiates with `/hubs/live-tracking`.
- [x] Client subscription methods are tested directly for organization, vehicle group, and vehicle groups.
- [x] Posting telemetry causes `VehicleStateUpdated` publishing to be invoked.
- [x] Restricted client cannot subscribe to another vehicle group.
- [x] Unauthorized client cannot negotiate hub access.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice06\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice06\`

**Dependencies:** Task 5.

**Files likely touched:**

- `tests/Fleety.E2E.Tests/Realtime/**`
- `tests/Fleety.E2E.Tests/Api/HttpTelemetryIngestionEndpointTests.cs`

**Estimated scope:** Medium.

## Task 7: Manual Runtime Verification

**Description:** Verify realtime update delivery against the local app.

**Acceptance criteria:**

- [x] Local app starts with SignalR hub mapped.
- [x] Development sign-in/bootstrap still works.
- [x] A test SignalR client negotiates with the hub.
- [ ] Posting telemetry emits `VehicleStateUpdated` to a real SignalR client.
- [x] Server process is stopped after verification.

**Verification:**

- [ ] `docker compose up -d postgres`
- [x] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] Scripted SignalR negotiate check succeeds.

Note: full real-client receive verification is deferred until a SignalR client package/tool is available; automated tests cover publisher invocation and target group payloads.

**Dependencies:** Task 6.

**Files likely touched:** None expected beyond notes.

**Estimated scope:** Small.

## Task 8: Update Documentation and Project Memory

**Description:** Keep project memory and user-facing docs current for SignalR live tracking.

**Acceptance criteria:**

- [x] `context.md`, `docs/architecture-context.md`, and `docs/next-iteration-context.md` mention the hub and publishing path.
- [x] `docs/user-manual.md` documents hub route, message name, and current limitation that no UI consumes it yet.
- [x] `tasks/phase-01-todo.md` marks Task 12 complete.
- [x] Next target is live tracking UI shell.

**Verification:**

- [x] Documentation is compact and current.
- [x] No stale "SignalR updates not implemented" text remains.

**Dependencies:** Task 7.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-06-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 06 Complete

- [x] SignalR hub exists and requires authentication.
- [x] Authorized subscriptions work.
- [x] Unauthorized subscriptions are rejected.
- [x] Accepted telemetry publishes `VehicleStateUpdated`.
- [x] Duplicate telemetry does not publish duplicate updates.
- [x] Build and tests pass.
- [x] Project docs are current.
