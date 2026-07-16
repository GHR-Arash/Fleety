# Slice 15 Todo: Vehicle Activity CSV Export

## Task 1: Define Vehicle Activity Report Contract

**Description:** Add the application-level request and row contract for vehicle activity reporting.

**Acceptance criteria:**

- [x] Request accepts optional `vehicleGroupId`, `from`, `to`, and `limit`.
- [x] Rows include vehicle/group identity, optional active driver, latest status/timestamps, trip counts, distance, duration, and route point count.
- [x] Service rejects or returns empty output for unauthorized requested vehicle groups.
- [x] Limit is normalized to a documented default and maximum.

**Verification:**

- [x] Application tests cover request normalization and unauthorized group behavior.

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Application/Reports/VehicleActivityReportDtos.cs`
- `src/Fleety.Application/Reports/VehicleActivityReportService.cs`
- `tests/Fleety.Application.Tests/Reports/VehicleActivityReportServiceTests.cs`

**Estimated scope:** Medium.

## Task 2: Add Vehicle Activity CSV Formatter

**Description:** Add CSV rendering for vehicle activity rows using the same formatting and hardening behavior as trip CSV export.

**Acceptance criteria:**

- [x] Header order is explicit and stable.
- [x] Empty result sets return header-only CSV.
- [x] Null active driver cells are empty.
- [x] Timestamps use ISO-8601 UTC/offset values.
- [x] Text cells are escaped for quotes, commas, newlines, and spreadsheet formula-control prefixes.

**Verification:**

- [x] Focused CSV formatter tests pass.

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Application/Reports/VehicleActivityCsvExportService.cs`
- `tests/Fleety.Application.Tests/Reports/VehicleActivityCsvExportServiceTests.cs`

**Estimated scope:** Small.

## Task 3: Implement Vehicle Activity Repository

**Description:** Add the infrastructure query that produces vehicle activity rows from vehicles, latest states, active driver assignments, drivers, and trips.

**Acceptance criteria:**

- [x] Query returns one row per active authorized vehicle.
- [x] Query includes vehicles with no trips in the period.
- [x] Query aggregates overlapping trips in the requested period.
- [x] Query includes latest status and telemetry timestamps when present.
- [x] Query includes active driver summary when present.
- [x] Query applies requested and claimed vehicle-group restrictions.

**Verification:**

- [x] Repository behavior is covered by direct relational infrastructure tests in Slice 16.

**Dependencies:** Tasks 1-2.

**Files likely touched:**

- `src/Fleety.Application/Reports/IVehicleActivityReportRepository.cs`
- `src/Fleety.Infrastructure/Reports/VehicleActivityReportRepository.cs`
- `src/Fleety.Infrastructure/Composition/ServiceCollectionExtensions.cs`
- `tests/Fleety.Infrastructure.Tests/**` or `tests/Fleety.E2E.Tests/Api/ReportsEndpointTests.cs`

**Estimated scope:** Medium.

## Task 4: Add Report Service and DI

**Description:** Add the application service that normalizes requests, enforces organization/vehicle-group access, and returns CSV export results.

**Acceptance criteria:**

- [x] Service uses `ICurrentOrganizationContext`.
- [x] Service passes organization ID and allowed vehicle-group IDs to the repository.
- [x] Unauthorized requested vehicle groups produce header-only CSV.
- [x] Service and repository are registered in the web/infrastructure composition roots.

**Verification:**

- [x] Application tests pass.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice15\`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Application/Reports/VehicleActivityReportService.cs`
- `src/Fleety.Web/Program.cs`
- `src/Fleety.Infrastructure/Composition/ServiceCollectionExtensions.cs`

**Estimated scope:** Small.

## Task 5: Expose `GET /api/reports/vehicle-activity.csv`

**Description:** Add the authenticated report endpoint for downloading vehicle activity CSV.

**Acceptance criteria:**

- [x] Endpoint accepts `vehicleGroupId`, `from`, `to`, and `limit`.
- [x] Endpoint returns `text/csv; charset=utf-8`.
- [x] Endpoint returns a `Content-Disposition` attachment filename.
- [x] Unauthenticated requests are rejected.
- [x] Restricted vehicle-group users only export allowed vehicle rows.

**Verification:**

- [x] E2E tests cover unauthenticated rejection, successful CSV response, filters, empty CSV, and vehicle-group restriction.

**Dependencies:** Task 4.

**Files likely touched:**

- `src/Fleety.Web/Api/ReportsEndpoint.cs`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/ReportsEndpointTests.cs`

**Estimated scope:** Medium.

## Task 6: Add UI Entry Point

**Description:** Add a discoverable vehicle activity export link to an existing authenticated page until a reports dashboard exists.

**Acceptance criteria:**

- [x] Authenticated users can find a vehicle activity export link.
- [x] Existing trip CSV export remains unchanged.
- [x] Link includes a sensible default limit and current group/date filters when present.
- [x] UI smoke test covers the link.

**Verification:**

- [x] UI smoke test passes.

**Dependencies:** Task 5.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/Trips.razor` or a new reports page
- `src/Fleety.Web/wwwroot/app.css`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small.

## Task 7: Update Docs and Project Memory

**Description:** Update current-state docs and task records after vehicle activity CSV export is implemented and verified.

**Acceptance criteria:**

- [x] `context.md` records vehicle activity CSV export as implemented.
- [x] `docs/architecture-context.md` records the report service/repository/API shape.
- [x] `docs/next-iteration-context.md` identifies the next Phase 2 target.
- [x] `docs/user-manual.md` documents the vehicle activity export endpoint and UI entry.
- [x] This todo records final verification results.

**Verification:**

- [x] `rg -n "vehicle-activity|VehicleActivity|Slice 15" context.md docs tasks src tests`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice15\`
- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice15\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice15\`

**Verification results:**

- [x] Debug application tests pass: 56/56.
- [x] Debug infrastructure tests pass: 20/20.
- [x] Debug E2E tests pass: 84/84.
- [x] Release build passes with 0 warnings and 0 errors.
- [x] Release E2E tests pass: 84/84.
- [x] Full Release suite passes: 230/230.

**Dependencies:** Tasks 1-6.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-15-todo.md`

**Estimated scope:** Small.

## Checkpoint: Vehicle Activity CSV Export Ready

- [x] Vehicle activity can be downloaded as CSV.
- [x] Rows include authorized active vehicles even when they have no trips.
- [x] Trip aggregates match the selected period.
- [x] Export rows respect organization and vehicle-group permissions.
- [x] Build and full test suite pass.
- [x] Next slice can address trip recalculation/audit behavior or reporting UI.
