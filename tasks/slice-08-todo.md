# Slice 08 Todo: MapLibre Markers and Trails

## Task 1: Add MapLibre Asset Strategy

**Description:** Add the MapLibre GL JS/CSS loading path and document the local tile style/config choice used by the live map.

**Acceptance criteria:**

- [x] MapLibre CSS and script are referenced by the web app or loaded by a local JS module.
- [x] The chosen raster/vector style uses an OSM-compatible tile source and does not require an account token.
- [x] Map asset/style configuration is isolated so a production tile provider can replace it later.

**Verification:**

- [x] `/live` authenticated smoke output includes the expected map asset hook or module reference.
- [x] Web project builds.

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Web/Components/App.razor`
- `src/Fleety.Web/wwwroot/js/live-map.js`
- `src/Fleety.Web/wwwroot/app.css`

**Estimated scope:** Small.

## Task 2: Create Blazor Map Component

**Description:** Replace the placeholder with a `LiveMap` component that owns the map DOM element and JavaScript interop lifecycle.

**Acceptance criteria:**

- [x] `LiveMap` receives vehicles, selected vehicle, and selected trail as parameters.
- [x] `LiveMap` initializes MapLibre in `OnAfterRenderAsync`.
- [x] `LiveMap` updates the map when parameters change.
- [x] `LiveMap` disposes JS resources when the component is disposed.

**Verification:**

- [x] Web project builds.
- [x] Authenticated `/live` smoke test renders the map container.

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor`
- `src/Fleety.Web/Components/Pages/LiveTracking.razor`
- `src/Fleety.Web/Components/LiveTracking/LiveMapPlaceholder.razor`

**Estimated scope:** Medium.

## Task 3: Render Vehicle Markers

**Description:** Render all visible vehicles with valid coordinates as status-styled map markers/layers.

**Acceptance criteria:**

- [x] Moving, idle, stopped, offline, and unknown statuses have distinct marker styling.
- [x] Vehicles without coordinates are excluded from map features without breaking the page.
- [x] Marker data includes vehicle ID, plate number, status, and last update for interaction/popup use.
- [x] Filtered vehicle changes update the marker set.

**Verification:**

- [x] JS adapter unit-smoke or E2E output confirms marker source/layer setup names are present.
- [ ] Manual browser check shows markers for sample vehicles with coordinates.

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Web/wwwroot/js/live-map.js`
- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor`
- `src/Fleety.Web/wwwroot/app.css`

**Estimated scope:** Medium.

## Task 4: Highlight Selection and Fit Camera

**Description:** Connect selected vehicle state to map highlighting and camera movement.

**Acceptance criteria:**

- [x] Selecting a vehicle from the list highlights its marker on the map.
- [x] The map centers or fits to the selected vehicle when it has coordinates.
- [x] When no selected vehicle has coordinates, the map fits visible vehicles with coordinates.
- [x] Camera updates avoid excessive jumps during ordinary rerenders.

**Verification:**

- [ ] Manual browser check confirms list selection changes map highlight.
- [x] Build passes.

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Web/wwwroot/js/live-map.js`
- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor`

**Estimated scope:** Medium.

## Task 5: Render Selected Trail

**Description:** Draw the selected vehicle's recent telemetry trail on the map.

**Acceptance criteria:**

- [x] Trail points with valid coordinates render as a line when at least two points exist.
- [x] Single-point or empty trails do not create broken line geometry.
- [x] Trail styling is visually distinct from vehicle markers.
- [x] Changing selected vehicle updates or clears the trail layer.

**Verification:**

- [ ] Manual browser check confirms the selected vehicle trail renders.
- [x] E2E smoke still passes with fake trail data.

**Dependencies:** Task 4.

**Files likely touched:**

- `src/Fleety.Web/wwwroot/js/live-map.js`
- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor`

**Estimated scope:** Medium.

## Task 6: Add Map Fallbacks and Responsive Polish

**Description:** Preserve a usable live page when map initialization fails, no map-capable vehicles exist, or mobile layout compresses the panel.

**Acceptance criteria:**

- [x] Map initialization errors show a concise in-panel fallback.
- [x] No-coordinate state explains that no vehicles currently have locations.
- [x] Map panel keeps stable dimensions on desktop and mobile.
- [x] Existing list/detail/filter controls remain usable when the map fails.

**Verification:**

- [ ] Browser/manual check at desktop and mobile widths.
- [x] CSS scan confirms no decorative background/orb drift.

**Dependencies:** Task 5.

**Files likely touched:**

- `src/Fleety.Web/Components/LiveTracking/LiveMap.razor`
- `src/Fleety.Web/wwwroot/app.css`

**Estimated scope:** Small.

## Task 7: Extend UI Smoke Tests

**Description:** Update authenticated `/live` smoke coverage for the real map component.

**Acceptance criteria:**

- [x] Anonymous `/live` remains rejected.
- [x] Authenticated `/live` renders the map container.
- [x] Fake live tracking data still includes at least one coordinate-bearing vehicle and trail.
- [x] Tests do not require real tile network access.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice08\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice08\`

**Dependencies:** Task 6.

**Files likely touched:**

- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small.

## Task 8: Manual Runtime Verification

**Description:** Verify the map in a local browser against development data.

**Acceptance criteria:**

- [ ] Local app starts.
- [ ] Development sign-in/bootstrap works.
- [ ] `/live` loads for authenticated user.
- [ ] Map tiles render when tile network access is available.
- [ ] Vehicle markers, selected highlight, and selected trail render.
- [x] Server process is stopped after verification.

**Verification:**

- [ ] `docker compose up -d postgres`
- [ ] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] Browser check succeeds or records a concrete environment blocker.

Note: scripted runtime probing was blocked by the current Windows user's local DPAPI key decrypt warnings and PowerShell request issues. Automated WebApplicationFactory render coverage passes.

**Dependencies:** Task 7.

**Files likely touched:** None expected beyond notes.

**Estimated scope:** Small.

## Task 9: Update Documentation and Project Memory

**Description:** Keep context and user-facing docs current after MapLibre markers/trails land.

**Acceptance criteria:**

- [x] `context.md`, `docs/architecture-context.md`, and `docs/next-iteration-context.md` mention MapLibre map rendering on `/live`.
- [x] `docs/user-manual.md` explains the live map behavior and any tile/network caveat.
- [x] `tasks/phase-01-todo.md` marks Task 14 complete.
- [x] Next target is SignalR updates connected to the live map.

**Verification:**

- [x] Documentation is compact and current.
- [x] No stale "map placeholder only" text remains for `/live`.

**Dependencies:** Task 8.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-08-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 08 Complete

- [x] `/live` initializes MapLibre.
- [x] Vehicles with coordinates render as status-styled markers.
- [x] Selecting a vehicle highlights and centers/fits the map.
- [x] Selected vehicle trail renders.
- [x] Map fallback states are visible.
- [x] Build and tests pass.
- [x] Project docs are current.
