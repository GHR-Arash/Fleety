# Slice 32 Todo: Geofence Alert Workflow Foundation

## Phase 1: Domain and Persistence Foundation

- [x] Task 1: Add alert domain model and constants
- [x] Task 2: Add alert repository contracts, DTOs, and services
- [x] Task 3: Add EF persistence and migration

## Phase 2: Alert Creation from Geofence Events

- [x] Task 4: Add geofence alert creation processor
- [x] Task 5: Wire alert creation into telemetry ingestion after geofence event persistence
- [x] Task 6: Add ingestion and processing tests

## Phase 3: APIs and UI

- [x] Task 7: Add alert list and status action APIs
- [x] Task 8: Add protected `/alerts` UI
- [x] Task 9: Add UI/API smoke coverage

## Phase 4: Docs and Verification

- [x] Task 10: Update docs and project memory
- [x] Task 11: Run final verification and runtime smoke

## Verification Commands

- [x] `dotnet test tests/Fleety.Domain.Tests/Fleety.Domain.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice32-domain\`
- [x] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice32-app\`
- [x] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice32-infra\`
- [x] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice32-e2e\`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice32\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice32\`

## Notes

- This slice creates durable alerts from already persisted geofence entered/exited events.
- Alert rule configuration, notifications, assignments, notes, schedules, duplicate suppression windows, and GPS-noise hysteresis remain deferred.
- Reuse organization and vehicle-group authorization paths.
- Keep generated build/test outputs in slice-specific `.artifacts` paths to avoid default `bin/obj` locks where possible.
- Final verification passes with `.artifacts\release-bin-slice32\`: Release build succeeds with 0 warnings and full Release suite passes 348/348 tests.
- Local PostgreSQL migration applies `AddAlerts`; runtime smoke confirms signed-in `/alerts` returns `200` and renders alert filter/empty-state markup.
