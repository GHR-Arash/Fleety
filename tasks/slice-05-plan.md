# Slice 05 Plan: Live Tracking APIs

## Overview

Expose authenticated live tracking read APIs over the latest vehicle state projection and recent telemetry history. This slice does not add SignalR or map UI yet; it creates the stable application/query surface that those later slices will consume.

## Scope

- Add application DTOs and request types for live vehicle summaries, selected vehicle detail, and recent trail points.
- Add a `LiveTrackingService` that enforces current organization and vehicle-group access rules.
- Extend repository ports and EF repositories to query latest state with vehicle/device/driver context and recent telemetry trail.
- Add authenticated Web endpoints:
  - `GET /api/live/vehicles`
  - `GET /api/live/vehicles/{vehicleId}`
  - `GET /api/live/vehicles/{vehicleId}/trail`
- Add automated tests for filtering, search, detail, trail, not-found behavior, and authorization boundaries.

## Non-Goals

- No SignalR hub or push updates.
- No live map UI.
- No trip detection.
- No geofence or alert logic.
- No caching layer; use PostgreSQL queries first.
- No schema migration unless query needs expose a missing persisted field.

## Architecture Decisions

- Keep live tracking reads in `Fleety.Application`, with Web only mapping HTTP routes and results.
- Prefer repository methods returning DTO-shaped read models or query result records rather than loading broad entity graphs in the service.
- Enforce organization isolation in every repository query by `OrganizationId`.
- Enforce vehicle-group access in the application service:
  - Organization administrators, fleet managers, dispatchers, maintenance managers, and read-only viewers can see organization vehicles unless later policy narrows this.
  - If `ICurrentOrganizationContext.VehicleGroupIds` is non-empty, restrict live reads to those vehicle groups.
- Treat vehicles without latest state as visible with `Unknown` status only if they are active; this helps the live map show registered but not-yet-reporting vehicles.
- Trail endpoint reads from `telemetry_records`, ordered by descending device timestamp, with bounded limit defaults to protect query cost.

## API Shape

### `GET /api/live/vehicles`

Query parameters:

- `status`: optional exact status filter.
- `vehicleGroupId`: optional group filter.
- `search`: optional case-insensitive search across plate number, device external ID, driver display name, and vehicle make/model.
- `limit`: optional bounded result limit.

Returns live vehicle summaries:

- vehicle identity, group, plate number, display fields.
- current driver/device summary when assigned.
- latest status, location, speed, heading, ignition, device timestamp, received timestamp, stale flag.

### `GET /api/live/vehicles/{vehicleId}`

Returns selected vehicle detail with the same latest state fields plus richer vehicle metadata and active assignment summaries. Returns `404` for missing, archived, cross-organization, or unauthorized-by-group vehicles.

### `GET /api/live/vehicles/{vehicleId}/trail`

Query parameters:

- `limit`: optional, default 100, max 500.
- `since`: optional lower bound by device timestamp.

Returns recent telemetry points in device timestamp order suitable for drawing a trail.

## Implementation Order

1. Define application live tracking DTOs, request types, and service contract.
2. Add repository query contracts for live vehicle state/detail and recent trail.
3. Implement EF queries and authorization filtering.
4. Add Web endpoint mapping and DI registration.
5. Add tests across Application/Infrastructure/E2E.
6. Run build/test verification and update project context/docs.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|---|---:|---|
| Query joins become too broad or fragile | Medium | Keep repository read models explicit and covered by infrastructure tests. |
| Vehicle-group authorization semantics are underdefined | Medium | Implement conservative filtering when claims include group IDs; document current policy. |
| Vehicles without telemetry disappear from live view | Medium | Return active vehicles with `Unknown` status and null location when no latest state exists. |
| Trail queries become expensive | Medium | Require organization/vehicle filter, order by indexed timestamp, and cap `limit`. |
| E2E setup becomes large | Low | Reuse existing dev/test fakes and telemetry ingestion helpers where possible. |

## Verification Strategy

- Application tests cover filtering and authorization rules with fake repositories.
- Infrastructure tests cover EF query shape against seeded data.
- E2E tests cover authenticated API routes and anonymous rejection.
- Full solution verification:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice05\
dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice05\
```

## Checkpoint: Slice 05 Complete

- Authenticated live vehicle list works.
- Selected live vehicle detail works.
- Recent trail endpoint works.
- Organization and vehicle-group filtering are tested.
- Docs and project context name SignalR as the next target.
