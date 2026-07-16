# Slice 08 Plan: MapLibre Markers and Trails

## Overview

Replace the `/live` map placeholder with a real MapLibre map that renders authorized vehicles and the selected vehicle trail from the existing live tracking page state. This slice keeps data loading server-owned in `LiveTracking.razor` and adds a thin JavaScript interop layer for map lifecycle, GeoJSON marker/trail updates, camera fitting, and selected-vehicle highlighting. It does not connect SignalR updates yet; the map updates when the Blazor page state changes through initial load, filtering, and selection.

## Current Inputs

- `/live` is a protected interactive server Blazor page.
- `LiveTrackingService` already provides vehicle summaries, selected vehicle detail, and recent trail.
- `LiveMapPlaceholder` owns the map panel region and has stable dimensions.
- MapLibre is the accepted first map provider with OpenStreetMap-compatible tiles.

## In Scope

- Load MapLibre GL JS/CSS for `Fleety.Web`.
- Replace placeholder internals with a real map container component.
- Convert vehicles and selected trail to map-safe DTOs/GeoJSON-like JS input.
- Render status-specific vehicle markers.
- Highlight the selected vehicle.
- Render selected vehicle recent trail as a line with point context.
- Fit/center the map to selected vehicle, selected trail, or visible vehicles.
- Show a clear fallback when no vehicles have coordinates or map initialization fails.
- Add automated smoke coverage for the rendered map container and asset references.

## Out of Scope

- SignalR browser client updates.
- Real-time marker movement without page refresh.
- Clustering and performance tuning for 1,000 visible vehicles.
- Production tile provider/commercial terms decision.
- Geofences, alerts, trips, or history playback.

## Architecture Decisions

- Use a JavaScript module under `src/Fleety.Web/wwwroot/js/live-map.js` as the MapLibre adapter. Blazor calls a small set of functions: initialize, update, select, and dispose.
- Keep `LiveTracking.razor` as the data owner. The map component receives parameters and uses `IJSRuntime`; it does not fetch fleet data itself.
- Prefer GeoJSON sources/layers for markers and trail over many DOM `Marker` objects. This is closer to the future 1,000-vehicle target and makes status styling data-driven.
- Use an OSM-compatible raster tile style initially so no account token is needed. Keep the style URL/config centralized for later production tile-provider replacement.
- Preserve the existing map panel dimensions and responsive layout so the rest of the live tracking shell is not reshaped.

## Component Shape

```text
LiveTracking.razor
└── LiveMap
    ├── map div reference
    ├── JS module lifecycle
    ├── vehicles input -> feature collection
    ├── selected vehicle id/detail
    └── trail input -> line feature
```

## Implementation Order

1. Add MapLibre assets and map adapter skeleton.
2. Replace `LiveMapPlaceholder` with `LiveMap` and wire Blazor lifecycle.
3. Render vehicle markers by status and selected vehicle highlight.
4. Render selected trail and camera fit behavior.
5. Add fallback/error states and responsive polish.
6. Add smoke tests and run build/test verification.
7. Update project memory and user manual.

## Risks and Mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| External tile/CDN access fails during local manual checks | Medium | Keep automated tests focused on local render/asset wiring; show map error state if JS init fails. |
| MapLibre JS lifecycle conflicts with Blazor rerenders | Medium | Use `OnAfterRenderAsync`, stable `ElementReference`, explicit update methods, and `IAsyncDisposable`. |
| Vehicles without coordinates break bounds fitting | Medium | Filter invalid coordinates before sending features; show empty-coordinate fallback. |
| Selected trail has fewer than two points | Low | Render points/selected marker and skip line layer when no valid line can be built. |
| Map colors become hard to distinguish | Low | Reuse status palette from `/live` CSS and define marker colors centrally in JS/CSS. |

## Verification Strategy

- Build:
  - `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice08\`
- E2E/UI smoke:
  - Anonymous `/live` remains rejected.
  - Authenticated `/live` renders the map container and MapLibre asset references.
  - Existing registry/live smoke tests remain green.
- Full tests:
  - `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice08\`
- Manual/browser:
  - Start local app, sign in, open `/live`.
  - Confirm map tiles render when network/tile provider is reachable.
  - Confirm markers, selected highlight, and trail render from sample telemetry.
  - Confirm no layout overlap at desktop and mobile widths.

## Completion Criteria

- `/live` initializes a MapLibre map in the existing map panel.
- Vehicles with coordinates render as status-styled markers.
- Selecting a vehicle highlights it and centers/fits the map.
- The selected vehicle recent trail renders on the map.
- Empty/no-coordinate and map-init failure states are visible.
- Build and tests pass with slice 08 output path.
- Docs identify SignalR browser updates as the next target.
