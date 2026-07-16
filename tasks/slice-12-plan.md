# Slice 12 Plan: Trip History APIs and UI

## Overview

Expose the trip history created in Slice 11 to authenticated users. This slice adds organization-scoped and vehicle-group-authorized trip read APIs, a protected `/trips` Blazor page with filters, and a trip detail view with summary metrics plus stored route points. It keeps recalculation, CSV export, map route rendering polish, and reporting out of scope so the first user-visible Phase 2 slice remains narrow.

## Current Inputs

- Slice 11 persists trips in `fleety.trips` and route points in `fleety.trip_route_points`.
- Trips have organization, vehicle, optional driver, lifecycle state, timestamps, distance, route point count, and source telemetry references.
- Route points have telemetry source, timestamp, coordinates, speed, heading, and sequence.
- Vehicle-group authorization exists and is enforced in live tracking reads.
- Asset registry UI patterns and protected page smoke tests already exist.

## In Scope

- Add trip read query DTOs and query rows in `Fleety.Application`.
- Add trip repository read methods for filtered trip lists, trip detail, and route points.
- Enforce organization scoping and vehicle-group narrowing for trip reads.
- Add authenticated endpoints:
  - `GET /api/trips`
  - `GET /api/trips/{tripId}`
  - `GET /api/trips/{tripId}/route`
- Add a protected `/trips` Blazor page with date, vehicle, driver, group, status filters, and result list.
- Add a detail panel or route page that shows summary metrics and route point table/list.
- Add focused service, repository, endpoint, and UI smoke tests.
- Update current docs and user manual.

## Out of Scope

- CSV exports.
- Trip recalculation endpoint/UI.
- Audit history for recalculation.
- Batch backfill over old telemetry.
- Full map polyline rendering for trip detail.
- Dashboard metrics or report pages.
- Geofence, alert, maintenance, or event workflows.

## API Shape

Trip list:

```text
GET /api/trips?vehicleId=&driverId=&vehicleGroupId=&status=&from=&to=&limit=
```

Trip detail:

```text
GET /api/trips/{tripId}
GET /api/trips/{tripId}/route
```

Initial response fields should include stable identifiers, vehicle summary, optional driver summary, start/end timestamps, duration, status, distance meters, route point count, and route coordinates for the route endpoint.

## Architecture Decisions

- Keep read orchestration in `TripHistoryService` under `Fleety.Application.Trips`.
- Keep EF query projection in `Fleety.Infrastructure.Trips`, returning application query rows rather than domain entities for list/detail reads.
- Reuse the existing current-organization and vehicle-group access pattern from live tracking.
- Keep UI page-local state; no frontend state library.
- Render route points as a readable table/list first. Map/polyline polish can follow once the read contract is stable.

## Dependency Graph

```text
Trip query DTOs/rows
  -> repository read contract
      -> EF query implementation
          -> application service authorization/filtering
              -> API endpoints
                  -> Blazor /trips UI
                      -> docs and verification
```

## Verification Strategy

Automated:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice12\
dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice12\
dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice12\
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice12\
```

Manual smoke:

1. Start PostgreSQL and the web app.
2. Bootstrap/sign in.
3. Ensure trip rows exist by posting moving/stopped telemetry or using existing Slice 11 data.
4. Open `/trips`.
5. Filter by date/status/vehicle where data exists.
6. Open a trip detail and confirm route points appear.

## Risks and Mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Trip reads leak restricted vehicle groups | High | Reuse explicit vehicle-group narrowing and add endpoint/service tests. |
| List queries become heavy with route points | Medium | Keep list projection summary-only; load route points only from route/detail path. |
| UI scope expands into full analytics | Medium | Limit Slice 12 to list/detail/route point visibility. |
| Active trips have no end timestamp | Medium | Represent active duration using current/latest timestamp and label status clearly. |
| Driver attribution may be null | Low | Treat driver as optional in DTOs and UI. |

## Completion Criteria

- Authenticated users can list authorized trips through API and `/trips`.
- Trip list supports vehicle, driver, group, status, and date-range filters.
- Trip detail and route endpoints return only authorized organization/vehicle data.
- `/trips` renders a useful trip list and route point detail for authorized users.
- Build and focused tests pass.
- Docs identify CSV export and recalculation as later Phase 2 scope.
