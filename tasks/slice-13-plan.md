# Slice 13 Plan: Trip Detail Route Map

## Overview

Complete the visible trip-detail experience by rendering selected trip route points on a MapLibre map inside `/trips`. Slice 12 already exposes authorized trip route points and shows them in a table; this slice adds a map view that fits the stored route, marks start/end points, and handles no-route/error states. CSV export, recalculation, and reporting remain separate Phase 2 slices.

## Current Inputs

- Trip history APIs and `/trips` UI are implemented.
- `GET /api/trips/{tripId}/route` returns ordered route points with timestamp, coordinates, speed, heading, sequence, and source telemetry ID.
- `/trips` already loads selected route points into page state.
- `/live` already serves local MapLibre GL JS/CSS from `wwwroot/vendor/maplibre`.
- `LiveMap.razor` and `LiveMap.razor.js` provide the current MapLibre interop pattern.
- Vehicle-group authorization is enforced server-side by `TripHistoryService`; the map should only render already-authorized route points.

## In Scope

- Add a trip route map component for `/trips`.
- Render a route polyline from ordered trip route points.
- Render start and end markers when route points exist.
- Fit the map camera to the selected route bounds.
- Update the map when the selected trip changes.
- Show clear empty/error overlays for no route points or MapLibre failures.
- Add UI smoke coverage that `/trips` renders the map region.
- Add JS/component-level guard tests where practical through E2E page render coverage.
- Update docs and project memory.

## Out of Scope

- CSV export.
- Trip recalculation endpoint/UI.
- Audit history for trip recalculation.
- Playback animation or time slider.
- Editing route points.
- Comparing multiple trips on one map.
- Reusing the live realtime SignalR connection.
- Changing trip route API shape unless a small UI-only field is essential.

## Architecture Decisions

- Create a dedicated trip map component rather than bending `LiveMap` around two domains. Live tracking has vehicle markers/realtime concerns; trip history needs a static route, start/end markers, and route-specific overlays.
- Reuse local MapLibre assets and JS loading logic from the live map adapter.
- Keep the route map as a child component under `/trips` with parameters for selected trip and route points.
- Keep route point loading in `Trips.razor`; the map should render state, not fetch data itself.
- Keep the table view as the fallback/inspection companion to the map.

## Dependency Graph

```text
Existing route point state in Trips.razor
  -> TripRouteMap component contract
      -> TripRouteMap JS interop adapter
          -> Trips.razor layout integration
              -> CSS/responsive behavior
                  -> E2E/UI smoke tests
                      -> docs and verification
```

## Proposed Component Shape

```text
src/Fleety.Web/Components/Trips/TripRouteMap.razor
src/Fleety.Web/Components/Trips/TripRouteMap.razor.js
```

Parameters:

- `TripDetailDto? Trip`
- `IReadOnlyCollection<TripRoutePointDto> RoutePoints`
- `bool IsLoading`

Expected behavior:

- No selected trip: show a neutral overlay.
- Selected trip with no route points: show an empty-route overlay.
- Selected trip with one route point: show a single point and fit camera around it.
- Selected trip with two or more points: render line plus start/end markers and fit bounds.

## Verification Strategy

Automated:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice13\
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice13\
dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice13\
```

Manual smoke:

1. Start PostgreSQL and the web app.
2. Bootstrap/sign in.
3. Ensure at least one trip has route points.
4. Open `/trips`.
5. Select a trip and confirm the map region appears.
6. Confirm route line/start/end markers render for trips with points.
7. Confirm trips with no points show a clear empty state and keep the table usable.

## Risks and Mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Map JS duplicates logic from `LiveMap` | Medium | Copy only the small MapLibre loader/style helpers now; extract shared JS later only if a third map appears. |
| Tile provider/network blocks visual map tiles | Medium | Keep overlays and vector route layers functional; tests assert app-rendered map region, not external tile availability. |
| Route points include invalid coordinates | Medium | Filter invalid coordinates in JS and show empty state if none are mappable. |
| Wide table plus map creates cramped layout | Medium | Use responsive CSS and keep map/table stacked inside the detail panel on narrow widths. |
| UI test cannot execute MapLibre in server-render smoke | Low | Cover protected render and map region markup in E2E; reserve visual tile validation for manual browser smoke. |

## Completion Criteria

- `/trips` displays a route map for the selected trip.
- The map updates when selecting a different trip.
- Start/end markers and route line render from stored route points.
- Empty and error states are handled without breaking trip detail.
- Build and focused E2E tests pass.
- Docs identify CSV export and recalculation as next Phase 2 scope.
