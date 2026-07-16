# Slice 07 Plan: Live Tracking UI Shell

## Overview

Build the first dispatcher-facing live tracking page at `/live`. This slice should load authorized live vehicle state from the existing live tracking APIs/application service and render a usable operational shell: filter/search controls, status summary, vehicle list, map placeholder region, selected vehicle detail panel, and recent trail list. It intentionally stops before MapLibre markers and SignalR client updates; those remain the next slices.

## Scope

- Add a protected Blazor interactive server page at `/live`.
- Add top navigation entry for Live.
- Load live vehicle summaries through `LiveTrackingService`.
- Support local UI filters for status, vehicle group, and search.
- Show fleet status counts for moving, idle, stopped, offline, and unknown.
- Show selectable vehicle list with status, plate, driver/device summary, and last update.
- Show a stable map placeholder panel sized for MapLibre integration in Slice 08.
- Show selected vehicle detail and recent trail from `LiveTrackingService`.
- Add UI smoke tests for anonymous rejection and authenticated render.

## Non-Goals

- No MapLibre map rendering yet.
- No SignalR browser client connection yet.
- No live marker updates without refresh yet.
- No geofences, alerts, trips, or clustering.
- No new public API endpoints or database changes.

## Component Plan

### Component Tree

```text
LiveTracking                         (page, owns data/load/filter/selection)
├── LiveTrackingSummary              (status counts)
├── LiveTrackingFilters              (search/status/group controls)
├── LiveVehicleList                  (vehicle list container)
│   └── LiveVehicleListItem          (single vehicle row)
├── LiveMapPlaceholder               (stable map region for next slice)
└── LiveVehicleDetailPanel           (selected details + trail)
    └── LiveTrailList                (recent telemetry points)
```

### Component Table

| Component | Action | Render Mode | State Owned | Purpose | Est. Lines |
|---|---|---|---|---|---:|
| `LiveTracking` | Create | InteractiveServer | vehicles, filters, selected vehicle, trail, loading/error state | Page orchestration | 140 |
| `LiveTrackingSummary` | Create | Inherits | none | Status count strip | 45 |
| `LiveTrackingFilters` | Create | Inherits | form inputs | Search/status/group filters | 80 |
| `LiveVehicleList` | Create | Inherits | none | List wrapper and empty state | 60 |
| `LiveVehicleListItem` | Create | Inherits | none | Compact row with status and metadata | 55 |
| `LiveMapPlaceholder` | Create | Inherits | none | Map-sized visual region with selected vehicle signal | 55 |
| `LiveVehicleDetailPanel` | Create | Inherits | none | Selected vehicle detail, coordinates, driver/device, trail | 100 |
| `LiveTrailList` | Create | Inherits | none | Trail point list | 50 |

### Data Flow

```text
LiveTracking owns:
  - IReadOnlyCollection<LiveVehicleSummaryDto> vehicles
  - LiveVehicleDetailDto? selectedVehicle
  - IReadOnlyCollection<LiveVehicleTrailPointDto> selectedTrail
  - filters: search/status/vehicleGroupId

LiveTracking -> LiveTrackingSummary: vehicles
LiveTracking -> LiveTrackingFilters: filter values, group options
LiveTrackingFilters -> LiveTracking: OnFiltersChanged
LiveTracking -> LiveVehicleList: filtered vehicles, selected id
LiveVehicleListItem -> LiveTracking: OnSelected(vehicleId)
LiveTracking -> LiveMapPlaceholder: filtered vehicles, selected vehicle
LiveTracking -> LiveVehicleDetailPanel: selectedVehicle, selectedTrail
```

## Architecture Decisions

- Use `LiveTrackingService` directly from Blazor like existing registry pages use application services.
- Keep the page dense and operational, not a marketing/hero layout.
- Keep map region stable with explicit min-height and responsive layout so MapLibre can be dropped in next slice without reshaping the page.
- Use local in-memory filtering on loaded live summaries for fast UI response; the service/API already enforce organization and vehicle-group authorization.
- Avoid introducing a frontend state library; page-local state is sufficient until SignalR client updates are added.
- Add shared CSS classes only as needed in `wwwroot/app.css`, matching the current panel/list/button visual language.

## Implementation Order

1. Add component model/helpers for status labels, timestamps, and location formatting.
2. Add leaf components: status summary, filter bar, vehicle list item, trail list.
3. Add container components: vehicle list, map placeholder, detail panel.
4. Add `/live` page that loads service data, applies filters, and handles selection.
5. Add navigation link and CSS.
6. Add UI smoke tests and update docs/task tracking.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|---|---:|---|
| Page becomes a large monolith | Medium | Split into focused components as planned. |
| UI shell implies real map behavior before MapLibre exists | Medium | Clearly render a map placeholder region without fake map interactivity. |
| Empty data states look broken | Medium | Include explicit empty/loading/error states for list, map, detail, and trail. |
| Component tests require too much fake setup | Low | Use existing authenticated UI smoke test pattern and fake `LiveTrackingService` dependencies through `ILiveTrackingRepository`. |
| Text/layout overflow on small screens | Medium | Use responsive grid and bounded panels with stable dimensions. |

## Verification Strategy

- Build and full tests:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice07\
dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice07\
```

- UI smoke tests:
  - anonymous `/live` rejected
  - authenticated `/live` renders page heading, filters, status summary, list, map placeholder, and detail panel

- Manual runtime check:
  - start app
  - sign in
  - browse to `/live`
  - confirm the shell renders with current live data and no layout overlap

## Checkpoint: Slice 07 Complete

- `/live` route exists and is protected.
- Page loads live vehicle summaries.
- Search/status/group filters are usable.
- Selecting a vehicle loads detail and trail.
- Map placeholder region is stable and ready for MapLibre.
- Docs and project context name MapLibre markers/trails as the next target.
