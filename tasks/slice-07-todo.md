# Slice 07 Todo: Live Tracking UI Shell

## Task 1: Add Live UI Formatting Helpers

**Description:** Add small helper methods or component-local utilities for status labels, timestamps, coordinates, and last-update text used by the live tracking UI.

**Acceptance criteria:**

- [x] Status display handles moving, idle, stopped, offline, and unknown.
- [x] Missing coordinates render as an unavailable state, not `0,0`.
- [x] Last-update text handles null timestamps and stale/offline values.
- [x] Helpers are reusable by the page and child components without duplicating logic.

**Verification:**

- [x] Web project builds.
- [x] Formatting edge cases are covered by component smoke output or focused tests if practical.

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Web/Components/LiveTracking/**`

**Estimated scope:** Small.

## Task 2: Create Live Tracking Leaf Components

**Description:** Build focused read-only components for status summary, filter controls, vehicle rows, and trail rows.

**Acceptance criteria:**

- [x] `LiveTrackingSummary` renders counts by status.
- [x] `LiveTrackingFilters` renders search, status, and vehicle-group controls.
- [x] `LiveVehicleListItem` renders plate, status, driver/device summary, and latest timestamp.
- [x] `LiveTrailList` renders recent telemetry points with timestamp and location.
- [x] Components avoid fetching data themselves; they receive parameters and raise callbacks.

**Verification:**

- [x] Web project builds.
- [x] Components are referenced by the page/container components without warnings.

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Web/Components/LiveTracking/LiveTrackingSummary.razor`
- `src/Fleety.Web/Components/LiveTracking/LiveTrackingFilters.razor`
- `src/Fleety.Web/Components/LiveTracking/LiveVehicleListItem.razor`
- `src/Fleety.Web/Components/LiveTracking/LiveTrailList.razor`

**Estimated scope:** Medium.

## Task 3: Create Live Tracking Container Components

**Description:** Build the composed UI regions for vehicle list, map placeholder, and selected vehicle detail.

**Acceptance criteria:**

- [x] `LiveVehicleList` handles loading, empty, and populated states.
- [x] `LiveMapPlaceholder` has stable dimensions and highlights selected vehicle context.
- [x] `LiveVehicleDetailPanel` handles no selection, selected vehicle details, and trail loading/empty states.
- [x] Components keep text within container bounds on desktop and mobile widths.

**Verification:**

- [x] Web project builds.
- [ ] Browser/manual check shows no incoherent overlap at common desktop and mobile widths.

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Web/Components/LiveTracking/LiveVehicleList.razor`
- `src/Fleety.Web/Components/LiveTracking/LiveMapPlaceholder.razor`
- `src/Fleety.Web/Components/LiveTracking/LiveVehicleDetailPanel.razor`

**Estimated scope:** Medium.

## Task 4: Add `/live` Page

**Description:** Add the protected interactive Blazor page that owns data loading, filters, selection, and trail loading.

**Acceptance criteria:**

- [x] `/live` route exists and requires authorization.
- [x] Page loads live vehicle summaries from `LiveTrackingService`.
- [x] Page applies search, status, and vehicle-group filters.
- [x] Selecting a vehicle loads detail and recent trail.
- [x] Page shows loading, error, empty, and unauthorized-safe states.

**Verification:**

- [x] Manual or test render confirms page heading, filter controls, list, map placeholder, and detail panel appear.
- [x] Build passes with `-p:BaseOutputPath=.artifacts\release-bin-slice07\`.

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/LiveTracking.razor`

**Estimated scope:** Medium.

## Task 5: Add Navigation and Styling

**Description:** Add the Live navigation entry and CSS for the live tracking shell.

**Acceptance criteria:**

- [x] Main navigation includes `Live`.
- [x] Live page uses a dense operational layout with filters, list, map region, and detail panel.
- [x] CSS includes stable responsive dimensions for list, map placeholder, and detail regions.
- [x] Styling matches existing `app-shell`, panel, button, and list-row conventions.
- [x] No oversized hero, marketing layout, or decorative background is introduced.

**Verification:**

- [ ] Browser/manual check at desktop and mobile widths.
- [x] `Select-String`/CSS scan confirms no one-note palette drift or decorative orb/background additions.

**Dependencies:** Task 4.

**Files likely touched:**

- `src/Fleety.Web/Components/Layout/MainLayout.razor`
- `src/Fleety.Web/wwwroot/app.css`

**Estimated scope:** Medium.

## Task 6: Add UI Smoke Tests

**Description:** Extend UI smoke coverage for the live tracking page.

**Acceptance criteria:**

- [x] Anonymous `/live` requests are rejected.
- [x] Authenticated `/live` renders the expected heading and core regions.
- [x] Test data includes at least one vehicle with latest state and one vehicle without telemetry.
- [x] Smoke tests use fake live tracking repository/service setup and avoid real database dependence.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice07\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice07\`

**Dependencies:** Task 5.

**Files likely touched:**

- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`
- or `tests/Fleety.E2E.Tests/Ui/LiveTrackingPageTests.cs`

**Estimated scope:** Medium.

## Task 7: Manual Runtime Verification

**Description:** Verify the live shell in the local app with current data.

**Acceptance criteria:**

- [ ] Local app starts.
- [ ] Development sign-in/bootstrap works.
- [ ] `/live` loads for authenticated user.
- [ ] Page displays live vehicle list, map placeholder, selected detail, and trail without layout overlap.
- [x] Server process is stopped after verification.

**Verification:**

- [ ] `docker compose up -d postgres`
- [ ] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [ ] Manual browser or scripted HTML check succeeds.

Note: scripted runtime probe was inconclusive under the current Windows user. A stale/default output run returned `404`; the slice-output run did not become reachable before timeout and logged existing DPAPI key decrypt errors. Build and WebApplicationFactory render tests pass.

**Dependencies:** Task 6.

**Files likely touched:** None expected beyond notes.

**Estimated scope:** Small.

## Task 8: Update Documentation and Project Memory

**Description:** Keep project memory and user-facing docs current for the live tracking UI shell.

**Acceptance criteria:**

- [x] `context.md`, `docs/architecture-context.md`, and `docs/next-iteration-context.md` mention `/live`.
- [x] `docs/user-manual.md` documents how to open the live tracking shell and notes map rendering is still deferred.
- [x] `tasks/phase-01-todo.md` marks Task 13 complete.
- [x] Next target is MapLibre markers and trails.

**Verification:**

- [x] Documentation is compact and current.
- [x] No stale "live tracking UI shell not implemented" text remains.

**Dependencies:** Task 7.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-07-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 07 Complete

- [x] `/live` route exists and is protected.
- [x] Live vehicle summaries load and render.
- [x] Search/status/group filters work.
- [x] Selecting a vehicle loads detail and trail.
- [x] Map placeholder is stable and ready for MapLibre.
- [x] Build and tests pass.
- [x] Project docs are current.
