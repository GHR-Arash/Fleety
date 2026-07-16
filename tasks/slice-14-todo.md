# Slice 14 Todo: Trip CSV Export

## Task 1: Define Trip Export Contract

**Description:** Define the filtered trip history CSV shape and add focused formatting tests before exposing the endpoint.

**Acceptance criteria:**

- [x] CSV headers and column order are explicit.
- [x] Rows include trip ID, vehicle plate/group, optional driver, status, start/end/last telemetry timestamps, duration, distance, and route point count.
- [x] CSV escaping handles commas, quotes, newlines, null optional values, and spreadsheet formula-control prefixes.

**Verification:**

- [x] Focused unit tests for CSV header and cell formatting pass.

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Application/Trips/TripCsvExportService.cs`
- `src/Fleety.Application/Trips/TripCsvExportDtos.cs`
- `tests/Fleety.Application.Tests/Trips/TripCsvExportServiceTests.cs`

**Estimated scope:** Medium.

## Task 2: Add Trip CSV Export Service

**Description:** Add an application service that exports the same filtered, authorized trip rows currently used by trip history list reads.

**Acceptance criteria:**

- [x] Export accepts `TripHistoryListRequest`.
- [x] Export reuses `TripHistoryService.ListAsync` or an equivalent shared authorized query path.
- [x] Restricted vehicle-group users only export allowed trips.
- [x] Empty result sets still return a valid header-only CSV.

**Verification:**

- [x] Application or endpoint tests cover filtered export, restricted export, and empty export.

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Application/Trips/TripCsvExportService.cs`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.Application.Tests/Trips/TripCsvExportServiceTests.cs`

**Estimated scope:** Medium.

## Task 3: Expose `GET /api/trips/export.csv`

**Description:** Add the authenticated CSV download endpoint under the existing trip API group.

**Acceptance criteria:**

- [x] Endpoint accepts `vehicleId`, `driverId`, `vehicleGroupId`, `status`, `from`, `to`, and `limit`.
- [x] Endpoint returns `text/csv; charset=utf-8`.
- [x] Endpoint returns a `Content-Disposition` attachment filename.
- [x] Unauthenticated requests are rejected.

**Verification:**

- [x] E2E tests cover unauthenticated rejection, successful CSV response, filter query behavior, and vehicle-group restriction.

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Web/Api/TripsEndpoint.cs`
- `tests/Fleety.E2E.Tests/Api/TripsEndpointTests.cs`

**Estimated scope:** Small.

## Task 4: Add `/trips` Export Action

**Description:** Add a user-facing export action to the trip history page that downloads CSV for the current filter state.

**Acceptance criteria:**

- [x] `/trips` renders a clear export action for signed-in users.
- [x] Export URL includes the current non-empty filter parameters.
- [x] The action does not break filtering, trip selection, route map rendering, or mobile layout.

**Verification:**

- [x] UI smoke test confirms authenticated `/trips` includes the export action.
- [x] E2E HTTP smoke confirms the export link is rendered and the authenticated CSV endpoint returns a CSV attachment.

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/Trips.razor`
- `src/Fleety.Web/wwwroot/app.css`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Small.

## Task 5: Update Docs and Project Memory

**Description:** Update current-state docs and task records after trip CSV export is implemented and verified.

**Acceptance criteria:**

- [x] `context.md` records trip CSV export as implemented.
- [x] `docs/architecture-context.md` records the export service/API shape.
- [x] `docs/next-iteration-context.md` identifies the next Phase 2 target.
- [x] `docs/user-manual.md` documents the `/trips` export action and API endpoint.
- [x] This todo records final verification results.

**Verification:**

- [x] `rg -n "export.csv|CSV|TripCsv|Slice 14" context.md docs tasks src tests`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice14\`
- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice14\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice14\`

**Verification results:**

- [x] Debug application tests pass: 49/49.
- [x] Debug E2E tests pass: 79/79.
- [x] Release build passes with 0 warnings and 0 errors.
- [x] Release E2E tests pass: 79/79.
- [x] Full Release suite passes: 218/218.

**Dependencies:** Tasks 1-4.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-14-todo.md`

**Estimated scope:** Small.

## Checkpoint: Trip CSV Export Ready

- [x] Filtered trip history can be downloaded as CSV.
- [x] Export rows respect organization and vehicle-group permissions.
- [x] CSV format is stable and spreadsheet-safe.
- [x] Build and full test suite pass.
- [x] Next slice can address vehicle activity export or trip recalculation/audit behavior.
