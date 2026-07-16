# Slice 09 Todo: SignalR Updates to Live Map

## Task 1: Add Browser SignalR Client Module

**Description:** Ensure `/live` can create a SignalR connection from the signed-in browser session through collocated JavaScript interop.

**Acceptance criteria:**

- [x] `Fleety.Web` loads the SignalR browser client from a collocated JS module.
- [x] Browser connection uses the signed-in browser session for the protected hub.
- [x] No server hub or publisher behavior changes are introduced for client setup.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice09\`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/LiveTracking.razor`
- `src/Fleety.Web/Components/Pages/LiveTracking.razor.js`

**Estimated scope:** Small.

## Task 2: Add Live Update Application Helper

**Description:** Add focused logic that applies a `VehicleStateUpdated` payload to an existing live vehicle summary list.

**Acceptance criteria:**

- [x] Matching vehicle summary is replaced with updated status, coordinates, speed, heading, ignition, timestamps, and stale flag.
- [x] Non-matching vehicle updates are ignored without throwing.
- [x] Existing driver/device/manufacturer/model fields are preserved.
- [x] Logic is testable without a running SignalR connection.

**Verification:**

- [x] Unit tests cover matching, non-matching, and coordinate/status changes.

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Web/Components/LiveTracking/LiveVehicleStateUpdater.cs`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs` or new focused test file

**Estimated scope:** Small.

## Task 3: Wire Hub Connection Lifecycle

**Description:** Connect `LiveTracking.razor` to `/hubs/live-tracking` after initial data load and dispose the connection cleanly.

**Acceptance criteria:**

- [x] Page creates a browser SignalR connection for `/hubs/live-tracking`.
- [x] Page starts the connection after initial render/load.
- [x] Page calls `SubscribeOrganization` after connection start.
- [x] Page unsubscribes/stops/disposes the connection on page disposal.

**Verification:**

- [x] Build passes.
- [x] Existing hub tests remain green.

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/LiveTracking.razor`

**Estimated scope:** Medium.

## Task 4: Handle VehicleStateUpdated Messages

**Description:** Update the live page state when the hub receives `VehicleStateUpdated`.

**Acceptance criteria:**

- [x] Vehicle list and status summary update without page refresh.
- [x] `LiveMap` receives updated vehicle parameters so marker position/status changes.
- [x] Current filters still apply after updates.
- [x] Updates for vehicles outside the loaded/authorized list are ignored.

**Verification:**

- [x] Unit/helper tests cover state application.
- [x] Authenticated `/live` smoke test still renders core regions.

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/LiveTracking.razor`
- `src/Fleety.Web/Components/LiveTracking/LiveVehicleStateUpdater.cs`

**Estimated scope:** Medium.

## Task 5: Refresh Selected Detail and Trail

**Description:** Keep the selected vehicle detail panel and selected trail current when that vehicle receives a live update.

**Acceptance criteria:**

- [x] If the updated vehicle is selected, selected detail refreshes or is patched with latest state fields.
- [x] Selected trail refreshes for the updated selected vehicle.
- [x] Detail/trail loading indicators do not flicker excessively during realtime updates.
- [x] Errors are surfaced without breaking the hub connection.

**Verification:**

- [x] Focused test or code path review confirms selected/non-selected behavior.
- [x] Build passes.

**Dependencies:** Task 4.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/LiveTracking.razor`

**Estimated scope:** Medium.

## Task 6: Add Connection State UI

**Description:** Render a compact realtime connection state indicator on `/live`.

**Acceptance criteria:**

- [x] Page displays connecting/live/reconnecting/offline states.
- [x] Reconnect and close events update the visible state.
- [x] Indicator fits existing page-header styling and mobile layout.
- [x] No instructional or marketing copy is added.

**Verification:**

- [x] Authenticated `/live` smoke test asserts the connection indicator exists.
- [x] CSS scan confirms no decorative background/orb drift.

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/LiveTracking.razor`
- `src/Fleety.Web/wwwroot/app.css`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small.

## Task 7: Extend Realtime Tests

**Description:** Add automated coverage for the client-facing realtime update behavior where feasible without a real browser.

**Acceptance criteria:**

- [x] Existing publisher/hub authorization tests remain green.
- [x] Update helper tests prove payload-to-vehicle-state behavior.
- [x] `/live` smoke coverage includes realtime indicator markup.
- [x] Tests do not depend on MapLibre CDN or browser tile access.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice09\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice09\`

**Dependencies:** Tasks 4 and 6.

**Files likely touched:**

- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Small.

## Task 8: Manual Runtime Verification

**Description:** Verify the live update loop locally if the environment allows the web app and browser/request tooling to run.

**Acceptance criteria:**

- [x] Local app starts.
- [ ] Development sign-in/bootstrap works.
- [ ] `/live` shows a live connection state.
- [ ] Posting telemetry moves/updates a marker without page refresh.
- [ ] Selected vehicle detail updates for selected vehicle telemetry.
- [ ] Server process is stopped after verification.

**Verification:**

- [ ] `docker compose up -d postgres`
- [ ] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] Browser check succeeds or records a concrete environment blocker.

Note: runtime probe reached Kestrel and `/live` returned the expected unauthenticated redirect. Full signed-in browser verification remains blocked by current Windows DPAPI key decrypt warnings.

**Dependencies:** Task 7.

**Files likely touched:** None expected beyond notes.

**Estimated scope:** Small.

## Task 9: Update Documentation and Project Memory

**Description:** Record the realtime browser update behavior and move Phase 1 toward final verification.

**Acceptance criteria:**

- [x] `context.md`, `docs/architecture-context.md`, and `docs/next-iteration-context.md` mention SignalR client updates on `/live`.
- [x] `docs/user-manual.md` explains live update behavior and connection state.
- [x] `tasks/phase-01-todo.md` marks Task 15 complete.
- [x] Next target is final Phase 1 verification and documentation.

**Verification:**

- [x] Documentation is compact and current.
- [x] No stale "browser live tracking page does not consume the hub yet" text remains.

**Dependencies:** Task 8.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-09-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 09 Complete

- [x] `/live` connects to `/hubs/live-tracking`.
- [x] Page subscribes to authorized live updates.
- [x] `VehicleStateUpdated` updates list/status/map marker state without refresh.
- [x] Selected vehicle detail/trail refreshes for selected vehicle updates.
- [x] Connection state is visible.
- [x] Build and tests pass.
- [x] Project docs are current.
