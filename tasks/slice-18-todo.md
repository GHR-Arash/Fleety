# Slice 18 Todo: Reports Entry Point

## Phase 1: UI Page Foundation

- [x] Add protected `/reports` page.
- [x] Add page heading and concise reports copy.
- [x] Load vehicle group filter options from `VehicleGroupService`.
- [x] Add vehicle group, from date, and to date filters.
- [x] Build `/api/reports/vehicle-activity.csv` export URL with `limit=500`.
- [x] Add stable test id for vehicle activity export link.
- [x] Add Reports link to primary navigation.

## Phase 2: Cleanup and Tests

- [x] Remove temporary vehicle activity CSV link from `/trips`.
- [x] Remove dead vehicle activity export URL builder from `Trips.razor`.
- [x] Keep trip CSV export on `/trips`.
- [x] Add `/reports` to anonymous rejection UI smoke route data.
- [x] Add `/reports` to authenticated render UI smoke route data.
- [x] Add report-specific UI smoke assertions for filters and export URL.
- [x] Update trips UI smoke assertions for the moved vehicle activity export action.
- [x] Run `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice18-e2e\`.

## Phase 3: Docs and Verification

- [x] Update `context.md`.
- [x] Update `docs/architecture-context.md`.
- [x] Update `docs/next-iteration-context.md`.
- [x] Update `docs/user-manual.md`.
- [x] Run release build with `.artifacts\release-bin-slice18\`.
- [x] Run full release tests with `.artifacts\release-bin-slice18\`.
- [x] Record any blocked commit or verification limitation in the final handoff.

## Deferred

- [ ] On-page report preview table.
- [ ] Dashboard metric cards.
- [ ] Scheduled report delivery.
- [ ] Role-specific report permissions.
- [ ] Route-point-derived in-window distance calculation.
