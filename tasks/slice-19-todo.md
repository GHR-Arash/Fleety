# Slice 19 Todo: Vehicle Activity Report Preview

## Phase 1: Application Service

- [x] Add `ListAsync` to `VehicleActivityReportService`.
- [x] Enforce current organization and vehicle-group authorization in `ListAsync`.
- [x] Normalize preview limit with the existing `1..1000` bounds.
- [x] Refactor `ExportCsvAsync` to reuse `ListAsync`.
- [x] Add application tests for authorized rows, unauthorized group, claims pass-through, and limit normalization.
- [x] Run `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj`.

## Phase 2: Reports UI

- [x] Inject `VehicleActivityReportService` into `Reports.razor`.
- [x] Load preview rows on initialization.
- [x] Render vehicle activity preview table.
- [x] Show loading, empty, and error states.
- [x] Add Apply button that reloads preview rows.
- [x] Add Reset button that clears filters and reloads preview rows.
- [x] Keep CSV export URL synchronized with selected filters.
- [x] Extend UI tests with an in-memory vehicle activity report repository.
- [x] Assert `/reports` renders seeded report rows and report controls.
- [x] Run `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice19-e2e\`.

## Phase 3: Docs and Verification

- [x] Update `context.md`.
- [x] Update `docs/architecture-context.md`.
- [x] Update `docs/next-iteration-context.md`.
- [x] Update `docs/user-manual.md`.
- [x] Run release build with `.artifacts\release-bin-slice19\`.
- [x] Run full release tests with `.artifacts\release-bin-slice19\`.
- [x] Record any blocked commit or verification limitation in the final handoff.

## Deferred

- [ ] New public report preview API endpoint.
- [ ] Charts and dashboard cards.
- [ ] Preview pagination.
- [ ] Scheduled reports.
- [ ] Role-specific report permissions.
- [ ] Route-point-derived in-window distance calculation.
