# Slice 11 Plan: Trip Detection Foundation

## Overview

Begin Phase 2 by turning accepted telemetry into persisted trip history. This slice adds the domain model, persistence, processing contract, and ingestion hook needed to detect trip starts/ends and store route points. It intentionally stops before trip list APIs, trip detail UI, CSV export, and recalculation workflows so the first Phase 2 increment stays focused and verifiable.

## Current Inputs

- Phase 1 live visibility loop is complete and browser-verified.
- Accepted HTTP telemetry is already persisted as `TelemetryRecord`.
- Latest vehicle state projection already runs after accepted telemetry.
- Driver/device assignment history exists and can identify the active driver at telemetry receipt time.
- PostgreSQL/EF Core migrations are the canonical schema path.
- Organization and vehicle-group authorization must remain server-side for later trip reads.

## In Scope

- Add trip aggregate/domain model for organization, vehicle, optional driver, start/end telemetry, timestamps, route metrics, and lifecycle state.
- Add route point storage tied to trips and source telemetry records.
- Add trip processing options for movement threshold, stop duration, and minimum trip duration/distance.
- Add a trip processor that consumes accepted telemetry in device timestamp order for one vehicle.
- Hook trip processing into the accepted HTTP telemetry workflow after telemetry persistence.
- Add EF Core mappings, repository interfaces/implementations, migration, and focused tests.
- Update current project memory and user manual only for newly available development behavior.

## Out of Scope

- Trip list/detail API endpoints.
- Trip UI pages or map route display.
- CSV exports.
- Manual recalculation endpoint/UI.
- Batch backfill over old telemetry.
- Geofence, alert, dashboard, maintenance, or reporting features.
- Production retention jobs or TimescaleDB optimization.

## Detection Rules for This Slice

- A trip starts when telemetry for a vehicle indicates movement above the configured speed threshold or ignition-on movement state.
- A trip remains active while movement continues or the stop gap has not exceeded the configured end threshold.
- A trip ends when the vehicle has been stopped/idle beyond the configured stop duration.
- Route points are appended only for telemetry with valid coordinates.
- Out-of-order telemetry is persisted but must not mutate already advanced trip state in this initial online processor.
- Duplicate telemetry idempotency must not duplicate route points.

## Architecture Decisions

- Keep trip entities in `Fleety.Domain` because trips become a core historical business concept.
- Keep trip processing in `Fleety.Processing`, parallel to latest vehicle state processing.
- Expose repository contracts from `Fleety.Application` so processing can remain persistence-agnostic.
- Persist trips and route points in PostgreSQL through `Fleety.Infrastructure`.
- Do not expose trip reads until the write model and detection rules are stable.
- Prefer simple online processing first; backfill/recalculation is a later Phase 2 slice.

## Dependency Graph

```text
Trip domain model
  -> application repository contracts
      -> EF Core mappings + migration
          -> trip processing service
              -> ingestion workflow hook
                  -> integration tests and docs
```

## Verification Strategy

Automated:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice11\
dotnet test tests\Fleety.Domain.Tests\Fleety.Domain.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice11\
dotnet test tests\Fleety.Processing.Tests\Fleety.Processing.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice11\
dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice11\
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice11\
```

Database:

```powershell
.\scripts\ef.ps1 migrations add AddTrips --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj --output-dir Persistence\Migrations
.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj
```

Manual smoke:

1. Start PostgreSQL and the web app.
2. Bootstrap/sign in if needed.
3. Create or reuse a vehicle/device assignment.
4. POST a short sequence of moving telemetry, then stopped telemetry.
5. Confirm trips and route points exist in PostgreSQL.

## Risks and Mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Trip rules become product-decision-heavy | Medium | Keep defaults explicit and configurable; document assumptions. |
| Online processor mishandles out-of-order telemetry | High | Ignore out-of-order mutation for this slice and cover with tests. |
| Route point volume grows quickly | Medium | Store only valid coordinate points now; retention/partitioning remains later. |
| Driver attribution is ambiguous across assignment changes | Medium | Attribute from the active driver assignment resolved at telemetry receipt time where available. |
| This slice expands into UI/reporting | Medium | Stop at persisted write model and test evidence. |

## Completion Criteria

- Trip and route point tables exist with EF migration.
- Accepted telemetry can create, update, and close a trip.
- Route points are appended without duplication for idempotent telemetry.
- Processing tests cover start, append, end, duplicate, invalid-coordinate, and out-of-order cases.
- E2E ingestion tests prove accepted telemetry invokes trip processing.
- Docs/context identify trip detection foundation as implemented and trip APIs/UI as next scope.
