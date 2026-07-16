# Slice 15 Plan: Vehicle Activity CSV Export

## Overview

Add the second Phase 2 export: vehicle activity CSV. This slice creates a report-oriented application query that summarizes authorized vehicle activity for a date window and exposes it as `GET /api/reports/vehicle-activity.csv`. The report should be useful before a full reports dashboard exists: one row per authorized active vehicle, with vehicle/group identity, latest status/telemetry, active driver when available, trip count, distance, active trip duration, and route point count for the selected period.

## Architecture Decisions

- Introduce a reporting namespace under `Fleety.Application.Reports` and `Fleety.Infrastructure.Reports` instead of forcing vehicle activity into the trip or live tracking services.
- Use a dedicated read repository for vehicle activity rows because the report spans vehicles, latest state, active assignments, drivers, and trips.
- Enforce organization and vehicle-group authorization in the application service before the repository query, mirroring live tracking and trip history behavior.
- Keep CSV formatting consistent with Slice 14: invariant numbers, ISO-8601 UTC/offset timestamps, header-only output for empty sets, and spreadsheet formula hardening.
- Keep the endpoint synchronous and bounded for MVP; large asynchronous report jobs remain deferred until measured need.
- Treat timezone behavior as unresolved; `from` and `to` query values are `DateTimeOffset` and output timestamps remain ISO-8601 UTC/offset values.

## Proposed API

```http
GET /api/reports/vehicle-activity.csv?vehicleGroupId={id}&from={timestamp}&to={timestamp}&limit=500
```

Optional query parameters:

- `vehicleGroupId`
- `from`
- `to`
- `limit`

Initial CSV columns:

- `VehicleId`
- `VehicleGroupId`
- `PlateNumber`
- `ActiveDriverId`
- `ActiveDriverName`
- `LatestStatus`
- `LastTelemetryAt`
- `LastReceivedAt`
- `TripCount`
- `CompletedTripCount`
- `ActiveTripCount`
- `DistanceMeters`
- `DurationSeconds`
- `RoutePointCount`

## Task List

### Task 1: Define Vehicle Activity Report Contract

- [ ] Add report request, row, and CSV result DTOs.
- [ ] Define default date behavior if `from`/`to` are omitted.
- [ ] Define default and maximum `limit`.
- [ ] Add application tests for request normalization and unauthorized requested vehicle group behavior.

### Task 2: Add CSV Formatter

- [ ] Add reusable CSV formatting helper or a report-specific formatter matching Slice 14 behavior.
- [ ] Cover headers, empty rows, null active driver, timestamp formatting, numeric formatting, quotes/newlines, and formula-control prefixes.
- [ ] Keep implementation small enough that shared CSV extraction can happen later if a third export repeats it.

### Checkpoint: Application Contract

- [ ] `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --no-restore`
- [ ] Report contract and CSV formatting are tested without EF.

### Task 3: Implement Vehicle Activity Repository

- [ ] Add `IVehicleActivityReportRepository`.
- [ ] Add EF implementation under `Fleety.Infrastructure.Reports`.
- [ ] Query active/non-archived vehicles in the current organization.
- [ ] Join latest vehicle state, active driver assignment/driver, and trips in the requested period.
- [ ] Apply vehicle-group claim narrowing and requested `vehicleGroupId`.
- [ ] Add infrastructure tests if current test harness can cover the query seam; otherwise cover the repository through E2E endpoint tests.

### Task 4: Add Report Service and DI

- [ ] Add `VehicleActivityReportService`.
- [ ] Enforce current organization and vehicle-group authorization in the service.
- [ ] Return header-only CSV when no rows match.
- [ ] Register application service and infrastructure repository in composition.

### Checkpoint: Report Query

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice15\`
- [ ] Focused service/repository tests pass.

### Task 5: Expose Reports Endpoint

- [ ] Add `ReportsEndpoint` with authenticated `GET /api/reports/vehicle-activity.csv`.
- [ ] Accept `vehicleGroupId`, `from`, `to`, and `limit`.
- [ ] Return `text/csv; charset=utf-8` and an attachment filename.
- [ ] Add E2E coverage for unauthenticated rejection, successful CSV response, date/group filters, empty header-only CSV, and vehicle-group restriction.

### Task 6: Add UI Entry Point

- [ ] Add a concise export entry point from an existing page, preferably `/trips` until a reports page exists.
- [ ] Preserve existing trip export behavior.
- [ ] Add UI smoke coverage that the authenticated page exposes the vehicle activity export link.

### Task 7: Update Docs and Project Memory

- [ ] Update `context.md`.
- [ ] Update `docs/architecture-context.md`.
- [ ] Update `docs/next-iteration-context.md`.
- [ ] Update `docs/user-manual.md`.
- [ ] Record final verification in `tasks/slice-15-todo.md`.

### Final Checkpoint

- [ ] Release build passes.
- [ ] Focused E2E Release tests pass.
- [ ] Full Release suite passes.
- [ ] Vehicle activity CSV rows respect organization and vehicle-group permissions.
- [ ] Next slice can address trip recalculation/audit behavior or a reports/dashboard entry point.

## Risks and Mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Report query becomes too broad for one slice | High | Limit initial report to vehicle + latest state + active driver + trip aggregate columns. |
| Authorization diverges from live/trip reads | High | Apply current organization and vehicle-group claims in `VehicleActivityReportService` and assert in E2E tests. |
| Date overlap semantics are ambiguous | Medium | Match trip list semantics: include trips overlapping the requested window. |
| CSV helper duplication with Slice 14 grows | Medium | Allow small duplication for this second export; extract shared helper only if implementation is clearly repeated. |
| Timezone expectations are unresolved | Medium | Keep offset-preserving inputs and ISO output; document timezone as unresolved reporting behavior. |

## Open Questions

- Should vehicle activity include archived vehicles with historical activity, or only active vehicles for the first report?
- Should the first UI entry live on `/trips`, `/live`, or a new minimal `/reports` page?
- Should active trip duration be calculated to `to`, current time, or last telemetry timestamp?
