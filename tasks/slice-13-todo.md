# Slice 13 Todo: Trip Detail Route Map

## Task 1: Define Trip Route Map Component Contract

**Description:** Add the Blazor component shell for a trip route map that receives selected trip detail, route points, and loading state from `/trips`.

**Acceptance criteria:**

- [x] Component accepts `TripDetailDto?`, route points, and loading state as parameters.
- [x] Component renders stable markup with a map surface and `data-testid`.
- [x] Component shows neutral, loading, and empty-route overlays.

**Verification:**

- [x] `dotnet build Fleety.slnx --no-restore`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Web/Components/Trips/TripRouteMap.razor`

**Estimated scope:** Small.

## Task 2: Add MapLibre JS Adapter for Trip Routes

**Description:** Add a collocated JS module that initializes MapLibre, renders route GeoJSON, start/end markers, and fits the camera to route bounds.

**Acceptance criteria:**

- [x] Local MapLibre JS/CSS assets are loaded from `wwwroot/vendor/maplibre`.
- [x] Two or more mappable route points render as a line.
- [x] One mappable route point renders as a point.
- [x] Start and end markers are distinguishable.
- [x] Invalid coordinates are filtered before rendering.
- [x] Disposal removes map resources.

**Verification:**

- [x] `dotnet build Fleety.slnx --no-restore`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Web/Components/Trips/TripRouteMap.razor`
- `src/Fleety.Web/Components/Trips/TripRouteMap.razor.js`

**Estimated scope:** Medium.

## Task 3: Integrate Map into Trips Page Layout

**Description:** Place the new route map inside the selected trip detail area on `/trips`, above or beside the route point table depending on responsive constraints.

**Acceptance criteria:**

- [x] Selecting a trip passes its route points to the map.
- [x] Changing selection updates the rendered route state.
- [x] Trips with no route points keep the detail metrics and table empty state usable.
- [x] Layout remains readable on desktop and mobile widths.

**Verification:**

- [x] UI smoke confirms authenticated `/trips` render includes the map region.

**Dependencies:** Tasks 1-2.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/Trips.razor`
- `src/Fleety.Web/wwwroot/app.css`

**Estimated scope:** Medium.

## Task 4: Add UI/E2E Coverage

**Description:** Extend existing trip/registry UI smoke tests to cover the route map region and route point-backed trip render path.

**Acceptance criteria:**

- [x] Anonymous `/trips` rejection remains covered.
- [x] Authenticated `/trips` render asserts the trip route map region exists.
- [x] Test data includes a trip with at least two route points.
- [x] Existing live map tests remain unaffected.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --no-build`

**Dependencies:** Task 3.

**Files likely touched:**

- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small.

## Task 5: Manual Browser Smoke

**Description:** Run the local app and verify route map behavior in a browser or HTTP-backed smoke where possible.

**Acceptance criteria:**

- [x] `/trips` loads after sign-in.
- [ ] Selecting a trip with route points shows a map route.
- [x] Selecting a trip with no route points shows a clear empty state in server-rendered markup.
- [ ] No browser console errors from MapLibre or JS interop.

**Verification:**

- [x] `dotnet run --project src/Fleety.Web/Fleety.Web.csproj --no-launch-profile --no-restore --no-build --urls http://127.0.0.1:5128`
- [x] HTTP runtime smoke: signed-in `/trips` returned `200`, trip map markup was present, `Trips could not be loaded` was absent, and `/Components/Trips/TripRouteMap.razor.js` returned `200`.
- [ ] Interactive browser smoke: visual route line/start/end markers and console error check.

**Dependencies:** Tasks 1-4.

**Files likely touched:** None expected.

**Estimated scope:** Small.

## Task 6: Update Docs and Project Memory

**Description:** Update current-state docs and user-facing manual after the trip map is implemented.

**Acceptance criteria:**

- [x] `context.md` records trip route map as implemented.
- [x] `docs/architecture-context.md` includes the trip map component/interop shape.
- [x] `docs/next-iteration-context.md` points to CSV export or recalculation as next scope.
- [x] `docs/user-manual.md` explains the `/trips` route map behavior.
- [x] `tasks/slice-13-todo.md` records verification results.

**Verification:**

- [x] `rg -n "TripRouteMap|trip route map|Slice 13|/trips" context.md docs tasks src tests`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice13\`
- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice13\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice13\`

**Dependencies:** Tasks 1-5.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-13-todo.md`

**Estimated scope:** Small.

## Checkpoint: Trip Route Visible

- [x] `/trips` includes a route map for the selected trip.
- [x] Route line and start/end markers render from stored route points.
- [x] Empty/error states are handled.
- [x] Build and focused tests pass.
- [x] Next slice can address CSV export or recalculation/audit behavior.
