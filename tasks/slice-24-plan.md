# Slice 24 Plan: Geofence Event History APIs and CSV Export

## Overview

Expose the geofence events generated in Slice 23 through authenticated read APIs and a CSV export. This slice should make stored geofence entry/exit history usable by operators and integrations without adding a Blazor UI, alert workflows, SignalR event publishing, or live-map geofence rendering.

## Scope

- Add application DTOs, query request/query types, repository contract, and service for geofence event history reads.
- Query `fleety.geofence_events` with vehicle, geofence, event type, date range, and limit filters.
- Include useful event context in read results: event ID, vehicle ID, vehicle group ID, plate number, geofence ID, geofence name/category, event type, occurrence timestamp, source telemetry ID, latitude, and longitude.
- Enforce organization isolation and vehicle-group authorization using the same current-organization pattern as trips and reports.
- Add authenticated API endpoints:
  - `GET /api/geofence-events`
  - `GET /api/geofence-events/export.csv`
- Add CSV export that reuses the same authorized application query path as the JSON list endpoint.
- Add infrastructure repository tests and E2E API/export tests.
- Update docs, project memory, and slice todo state.

## Out of Scope

- Blazor geofence event history UI.
- Live-map geofence rendering.
- Alert creation or alert rule integration.
- SignalR updates for geofence events.
- Event detail endpoint by ID unless needed by tests.
- Event acknowledgements, notes, assignment, or resolution workflow.
- GPS noise/hysteresis improvements.
- Backfilling historical telemetry into geofence events.
- Polygon geofences or active schedule evaluation.

## Architecture Decisions

- Keep reads under `Fleety.Application.Geofences` so geofence management and geofence event history stay in one application namespace.
- Add a separate `IGeofenceEventHistoryRepository` rather than extending the processing repository; processing writes and operational reads have different query needs.
- Model event list filters as `GeofenceEventHistoryRequest` at the API/application boundary and `GeofenceEventHistoryQuery` at the repository boundary.
- Join events to vehicles and geofences in infrastructure so DTOs can show plate number, vehicle group, geofence name, and category without adding follow-up queries.
- Authorization rule:
  - Always restrict by current organization.
  - If the current user has vehicle-group restrictions, only return events whose vehicle belongs to an allowed vehicle group.
  - If a requested `vehicleGroupId` is not allowed, return an empty list.
- CSV export should be a small service or method that calls the same history service list path, matching trip and vehicle activity export behavior.
- Use deterministic ordering: newest events first, then stable event ID ordering if needed.
- Normalize `limit` with a default and maximum, matching existing read APIs.

## Query Semantics

- `vehicleId`: optional exact vehicle filter.
- `vehicleGroupId`: optional vehicle group filter, authorized through current organization vehicle-group access.
- `geofenceId`: optional exact geofence filter.
- `eventType`: optional trim-normalized event type filter. Supported values are `GeofenceEntered` and `GeofenceExited`; unsupported non-empty values should return an empty result rather than leaking validation detail.
- `from`: optional lower bound on event `OccurredAt`, inclusive.
- `to`: optional upper bound on event `OccurredAt`, inclusive.
- `limit`: clamp to a safe range, default 100, max 500.
- Results should be ordered by `OccurredAt` descending.

## Task List

### Phase 1: Application Contract

- [ ] Task 1: Add geofence event history DTOs, queries, repository contract, and service
- [ ] Task 2: Add CSV export builder/service

### Checkpoint: Application

- [ ] Application project builds.
- [ ] CSV builder has focused tests for headers, escaping, timestamps, and formula hardening.

### Phase 2: Infrastructure Read Model

- [ ] Task 3: Implement EF geofence event history repository
- [ ] Task 4: Add infrastructure repository tests

### Checkpoint: Repository

- [ ] Repository tests prove organization filtering, vehicle-group authorization, event filters, date filters, and ordering.
- [ ] Infrastructure project tests pass.

### Phase 3: API Surface

- [ ] Task 5: Add geofence event history endpoints and DI registration
- [ ] Task 6: Add E2E API and CSV export tests

### Checkpoint: API

- [ ] Authenticated JSON endpoint returns authorized filtered event rows.
- [ ] Unauthenticated requests are rejected.
- [ ] CSV endpoint returns a CSV attachment using the same filters.
- [ ] Restricted vehicle-group users cannot see other group events.

### Phase 4: Documentation and Verification

- [ ] Task 7: Update docs, project memory, and slice todo
- [ ] Task 8: Run final verification

### Checkpoint: Complete

- [ ] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-app\`
- [ ] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-infra\`
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice24\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice24\`
- [ ] Docs describe geofence event read/export capability and still-deferred UI, alerts, SignalR event publishing, and live-map geofence rendering.

## Detailed Tasks

## Task 1: Add geofence event history DTOs, queries, repository contract, and service

**Description:** Add the application read model and service that translate user-facing filters into authorized repository queries.

**Acceptance criteria:**
- [ ] DTO includes event, vehicle, geofence, event type, timestamp, source telemetry, and coordinates.
- [ ] Request/query supports vehicle, vehicle group, geofence, event type, date range, and limit filters.
- [ ] Service enforces current organization and current vehicle-group restrictions.
- [ ] Unsupported event type filters return an empty list.
- [ ] Limit is clamped to default 100 and max 500.

**Verification:**
- [ ] Application tests cover unrestricted access, restricted vehicle-group access, blocked requested group, unsupported event type, and limit clamping.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Application/Geofences/*`
- `tests/Fleety.Application.Tests/Geofences/*`

**Estimated scope:** Medium

## Task 2: Add CSV export builder/service

**Description:** Add CSV export for geofence event history using the same authorized list service.

**Acceptance criteria:**
- [ ] CSV headers include event, vehicle, geofence, type, timestamp, source telemetry, latitude, and longitude fields.
- [ ] CSV timestamps are ISO-8601 UTC/offset values.
- [ ] CSV escaping handles commas, quotes, newlines, and spreadsheet formula prefixes.
- [ ] Export filename uses a `fleety-geofence-events-<timestamp>.csv` pattern.
- [ ] CSV export calls the same service path as JSON listing.

**Verification:**
- [ ] Application tests cover CSV headers, one exported row, escaping, and formula hardening.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Application/Geofences/*`
- `tests/Fleety.Application.Tests/Geofences/*`

**Estimated scope:** Small

## Task 3: Implement EF geofence event history repository

**Description:** Query persisted geofence events with vehicle/geofence context and filters.

**Acceptance criteria:**
- [ ] Repository joins `GeofenceEvents`, `Vehicles`, and `Geofences`.
- [ ] Organization filter is mandatory.
- [ ] Vehicle-group restrictions and requested vehicle group filter are applied through the vehicle row.
- [ ] Optional filters for vehicle, geofence, event type, from, and to are applied.
- [ ] Results are ordered newest first and limited after filters.
- [ ] Repository is registered in infrastructure DI.

**Verification:**
- [ ] Infrastructure project builds.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Infrastructure/Geofences/*`
- `src/Fleety.Infrastructure/Composition/ServiceCollectionExtensions.cs`

**Estimated scope:** Medium

## Task 4: Add infrastructure repository tests

**Description:** Add relational SQLite tests for the geofence event history repository.

**Acceptance criteria:**
- [ ] Tests prove organization isolation.
- [ ] Tests prove current vehicle-group restrictions.
- [ ] Tests prove requested vehicle group, vehicle, geofence, event type, and date filters.
- [ ] Tests prove newest-first ordering and limit behavior.
- [ ] Tests prove event context fields are projected correctly.

**Verification:**
- [ ] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-infra\`

**Dependencies:** Task 3

**Files likely touched:**
- `tests/Fleety.Infrastructure.Tests/Geofences/*`

**Estimated scope:** Medium

## Task 5: Add geofence event history endpoints and DI registration

**Description:** Expose authenticated JSON and CSV endpoints for geofence event history.

**Acceptance criteria:**
- [ ] `GET /api/geofence-events` returns JSON list results.
- [ ] `GET /api/geofence-events/export.csv` returns a CSV attachment.
- [ ] Both endpoints accept the planned filters.
- [ ] Both endpoints require signed-in user authorization.
- [ ] `Program.cs` registers the geofence event history service and CSV export service.
- [ ] Endpoint is mapped from `Program.cs`.

**Verification:**
- [ ] Web project builds.

**Dependencies:** Tasks 1-3

**Files likely touched:**
- `src/Fleety.Web/Api/GeofenceEventsEndpoint.cs`
- `src/Fleety.Web/Program.cs`

**Estimated scope:** Small

## Task 6: Add E2E API and CSV export tests

**Description:** Add end-to-end tests proving the new endpoints work through the real web host and authorization layer.

**Acceptance criteria:**
- [ ] Authenticated list request returns authorized event rows with vehicle/geofence context.
- [ ] Query filters are passed through at least one representative E2E case.
- [ ] CSV export returns `text/csv` content and expected headers/row data.
- [ ] Anonymous requests are rejected.
- [ ] Restricted users cannot see events from vehicles outside their vehicle-group claims.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-e2e\`

**Dependencies:** Task 5

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Api/*`

**Estimated scope:** Medium

## Task 7: Update docs, project memory, and todo

**Description:** Record that geofence event history reads and CSV export are implemented and clarify remaining deferred features.

**Acceptance criteria:**
- [ ] `context.md` notes geofence event history APIs and CSV export.
- [ ] `docs/architecture-context.md` records endpoint and authorization behavior.
- [ ] `docs/next-iteration-context.md` records Slice 24 completion and next focus.
- [ ] `docs/user-manual.md` documents endpoint usage and filters.
- [ ] `tasks/slice-24-todo.md` is checked off as work progresses.
- [ ] Docs still mark geofence event UI, alerts, SignalR event publishing, live-map geofence rendering, and polygon geofences as deferred.

**Verification:**
- [ ] Docs and manual are internally consistent with implemented endpoints.

**Dependencies:** Tasks 1-6

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-24-todo.md`

**Estimated scope:** Small

## Task 8: Run final verification

**Description:** Run focused tests, Release build, and full Release suite with slice-specific output paths.

**Acceptance criteria:**
- [ ] Focused application tests pass.
- [ ] Focused infrastructure tests pass.
- [ ] Focused E2E tests pass.
- [ ] Release build succeeds with zero warnings.
- [ ] Full Release test suite passes.

**Verification:**
- [ ] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-app\`
- [ ] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-infra\`
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice24-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice24\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice24\`

**Dependencies:** Tasks 1-7

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Event history reads leak vehicle-group restricted events. | High | Enforce group restrictions in application query construction and repository filters; add infrastructure and E2E restricted-user tests. |
| CSV export bypasses JSON authorization semantics. | High | CSV service must call the same application list service used by JSON endpoint. |
| Query joins become inefficient as event volume grows. | Medium | Use existing event indexes and bounded `limit`; defer pagination/cursors until event volume requires it. |
| Unsupported event type behavior becomes inconsistent. | Low | Normalize in application service and return empty results for unsupported values. |
| CSV content can trigger spreadsheet formulas. | Medium | Reuse the hardening pattern from trip CSV export. |

## Open Questions

- Should event history eventually include active driver details at event time, or keep Slice 24 limited to vehicle/geofence context?
- Should pagination use cursor-based continuation later instead of only `limit`?
- Should event history UI be the next slice, or should live-map geofence rendering come first?

## Parallelization Opportunities

- CSV builder tests can be implemented after DTO names are settled.
- Infrastructure repository tests and E2E endpoint tests should wait for the application query contract.
- Documentation can be updated after endpoint paths and filters are final.
