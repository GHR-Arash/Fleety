# Slice 02E Todo: Asset Registry UI Pages

Status: UI implementation and smoke coverage are complete. Full no-build test suite passes. Full solution build passes with alternate output path `.artifacts\release-bin-slice02e\`; the default output path still has a stale `testhost` lock under `Fleety.Ingestion.Tests`.

## Task 1: Add Registry Navigation and Shared Styling

**Description:** Add a compact authenticated registry navigation surface and shared styles needed by the new pages.

**Acceptance criteria:**

- [x] Main layout exposes links for vehicle groups, vehicles, drivers, devices, and assignments.
- [x] Shared CSS supports tables/lists, compact forms, secondary/danger buttons, alerts, and responsive layouts.
- [x] Existing `/vehicle-groups` page still renders correctly.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice02e\`
- [x] E2E or component smoke check confirms protected registry routes reject anonymous users.

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Web/Components/Layout/**`
- `src/Fleety.Web/wwwroot/app.css`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Small.

## Task 2: Add Vehicle Registry Page

**Description:** Add an authenticated `/vehicles` page for listing, creating, updating, and archiving vehicles.

**Acceptance criteria:**

- [x] Page lists active vehicles with plate, group, key details, and status.
- [x] Page supports creating vehicles from existing vehicle groups.
- [x] Page supports editing vehicle details.
- [x] Page supports archiving a vehicle and refreshing the list.
- [x] Loading, empty, validation, conflict, and unauthorized states are handled.

**Verification:**

- [x] UI smoke test covers `/vehicles` anonymous rejection and authenticated render.
- [ ] Manual local check can create, edit, and archive a vehicle.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice02e\`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/Vehicles.razor`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 3: Add Driver Registry Page

**Description:** Add an authenticated `/drivers` page for listing, creating, updating, suspending/reactivating, and archiving drivers.

**Acceptance criteria:**

- [x] Page lists non-archived drivers with contact/license fields and status.
- [x] Page supports creating drivers.
- [x] Page supports editing driver profile fields.
- [x] Page supports status changes between active and suspended.
- [x] Page supports archiving a driver.

**Verification:**

- [x] UI smoke test covers `/drivers` anonymous rejection and authenticated render.
- [ ] Manual local check can create, edit, suspend/reactivate, and archive a driver.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice02e\`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/Drivers.razor`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 4: Add Tracking Device Registry Page

**Description:** Add an authenticated `/devices` page for listing, creating, status changes, and secret rotation.

**Acceptance criteria:**

- [x] Page lists non-archived tracking devices with external ID, protocol, status, and last seen timestamp.
- [x] Page supports creating a device and shows the one-time plaintext secret from the create response.
- [x] Page supports active/inactive status changes.
- [x] Page supports secret rotation and shows the new one-time plaintext secret.
- [x] Normal list/detail UI does not expose plaintext secrets or secret hashes.

**Verification:**

- [x] UI smoke test covers `/devices` anonymous rejection and authenticated render.
- [ ] Manual local check can create a device, change status, and rotate secret.
- [ ] Manual check confirms normal device list does not expose secret/hash.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice02e\`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/Devices.razor`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 5: Add Assignment Management Page

**Description:** Add an authenticated `/assignments` page for active driver/device assignment management.

**Acceptance criteria:**

- [x] Page loads vehicles, drivers, devices, and current assignment history.
- [x] Page supports creating driver assignments.
- [x] Page supports ending active driver assignments.
- [x] Page supports creating device assignments.
- [x] Page supports ending active device assignments.
- [x] Conflict, suspended driver, and inactive device errors are shown clearly.

**Verification:**

- [x] UI smoke test covers `/assignments` anonymous rejection and authenticated render.
- [ ] Manual local check can assign/end driver and device assignments.
- [ ] Manual local check confirms replacement requires ending the active assignment first.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice02e\`

**Dependencies:** Tasks 2, 3, and 4.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/Assignments.razor`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 6: Add UI Smoke/E2E Coverage

**Description:** Add focused route and render tests for the asset registry pages without over-testing Blazor internals.

**Acceptance criteria:**

- [x] Anonymous users are rejected from `/vehicles`, `/drivers`, `/devices`, and `/assignments`.
- [x] Authenticated render smoke tests cover each new page with in-memory service/repository fakes where practical.
- [x] Existing API E2E tests still pass.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Tasks 2 through 5.

**Files likely touched:**

- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 7: Manual Browser Verification

**Description:** Verify the registry UI through the local development sign-in flow and PostgreSQL-backed app.

**Acceptance criteria:**

- [ ] `/vehicles` create/edit/archive works locally.
- [ ] `/drivers` create/edit/status/archive works locally.
- [ ] `/devices` create/status/rotate-secret works locally.
- [ ] `/assignments` driver/device assign/end works locally.
- [ ] The UI remains usable on narrow desktop/mobile-width viewports.

**Verification:**

- [ ] `dotnet run --no-restore --project src\Fleety.Web\Fleety.Web.csproj --launch-profile http`
- [ ] Manual browser check completed.

**Dependencies:** Task 6.

**Files likely touched:**

- None expected beyond verification notes.

**Estimated scope:** Small.

## Task 8: Update Documentation and Task Tracking

**Description:** Update project memory and the concise user manual for the new UI workflows.

**Acceptance criteria:**

- [x] `docs/user-manual.md` lists new UI pages and keeps endpoint details concise.
- [x] `context.md`, architecture context, next-iteration context, and task files reflect completed asset registry UI.
- [x] `tasks/slice-02-todo.md` and `tasks/phase-01-todo.md` mark UI work complete.
- [x] Next target is administrative audit logging.

**Verification:**

- [x] Documentation is compact and current.
- [x] No stale "not implemented" UI text remains.

**Dependencies:** Task 7.

**Files likely touched:**

- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/slice-02-todo.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-02e-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 02E Complete

- [x] Vehicle, driver, device, and assignment UI pages exist.
- [ ] Core registry workflows work from the browser.
- [ ] Build and tests pass.
- [ ] Manual browser verification is complete.
- [x] User manual is updated.
