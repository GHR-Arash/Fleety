# Slice 32 Plan: Geofence Alert Workflow Foundation

## Overview

Add the first durable operational alert workflow for geofence entry/exit events. Slice 31 already publishes persisted geofence events in realtime; this slice turns those events into actionable alerts that dispatchers can list, filter, acknowledge, and resolve. The slice intentionally stays narrow: geofence-event alerts only, a default built-in rule policy, no notification channels, no schedules, and no GPS-noise hysteresis.

## Scope

- Add alert domain model, statuses, and persistence.
- Create alerts from persisted geofence entered/exited events during telemetry ingestion.
- Avoid duplicate open alerts for the same organization, vehicle, geofence, event type, and source geofence event.
- Add alert read model/service with organization and vehicle-group authorization.
- Expose authenticated alert list and status-action APIs.
- Add protected `/alerts` UI with filters and acknowledge/resolve actions.
- Add audit records for acknowledge and resolve actions.
- Add focused domain/application/infrastructure/E2E coverage.
- Update docs, `context.md`, and this slice todo.

## Out of Scope

- Configurable alert rules UI.
- Overspeed, idle, offline, maintenance, or trip alerts.
- Notification delivery through email, SMS, push, web notifications, or webhooks.
- Alert assignment, notes, comments, escalation, severity configuration, or SLA timers.
- Duplicate suppression windows beyond idempotent creation from one source geofence event.
- Geofence schedule evaluation.
- GPS-noise hysteresis or boundary debounce.
- Realtime alert SignalR delivery; realtime geofence events already exist.

## Architecture Decisions

- Store alerts as first-class durable rows, separate from `fleety.geofence_events`.
- For this foundation, geofence entered/exited events are treated as built-in alert sources without a configurable rule table.
- Keep alert creation in application/processing flow after geofence event persistence, so only durable events create alerts.
- Reuse existing organization and vehicle-group authorization patterns for alert reads/actions.
- Use status lifecycle `Open -> Acknowledged -> Resolved`; allow resolving directly from `Open`.
- Preserve source traceability through `SourceType`, `SourceEventId`, optional telemetry/geofence IDs, vehicle context, timestamp, and coordinates.
- Add audit records for user-driven acknowledge/resolve actions, not for automatic alert creation.

## Task List

### Phase 1: Domain and Persistence Foundation

- [ ] Task 1: Add alert domain model and constants
- [ ] Task 2: Add alert repository contracts, DTOs, and services
- [ ] Task 3: Add EF persistence and migration

### Checkpoint: Foundation

- [ ] Domain tests cover status transitions.
- [ ] Infrastructure tests cover alert persistence and source idempotency.
- [ ] Application project builds without Web dependencies.

### Phase 2: Alert Creation from Geofence Events

- [ ] Task 4: Add geofence alert creation processor
- [ ] Task 5: Wire alert creation into telemetry ingestion after geofence event persistence
- [ ] Task 6: Add ingestion and processing tests

### Checkpoint: Creation Flow

- [ ] Accepted telemetry that creates geofence events also creates open alerts.
- [ ] First observations, repeated same-state telemetry, out-of-order telemetry, duplicate telemetry, and rejected telemetry do not create alerts.
- [ ] Existing realtime geofence event publishing remains unchanged.

### Phase 3: APIs and UI

- [ ] Task 7: Add alert list and status action APIs
- [ ] Task 8: Add protected `/alerts` UI
- [ ] Task 9: Add UI/API smoke coverage

### Checkpoint: Dispatcher Workflow

- [ ] Users can list/filter alerts.
- [ ] Users can acknowledge open alerts.
- [ ] Users can resolve open or acknowledged alerts.
- [ ] Vehicle-group restricted users only see and act on authorized alerts.

### Phase 4: Docs and Verification

- [ ] Task 10: Update docs and project memory
- [ ] Task 11: Run final verification and runtime smoke

### Checkpoint: Complete

- [ ] `dotnet test tests/Fleety.Domain.Tests/Fleety.Domain.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice32-domain\`
- [ ] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice32-app\`
- [ ] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice32-infra\`
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice32-e2e\`
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice32\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice32\`
- [ ] Runtime smoke confirms signed-in `/alerts` returns `200` and alert workflow markup is present.

## Detailed Tasks

## Task 1: Add alert domain model and constants

**Description:** Introduce the core alert aggregate with source traceability and the status lifecycle needed by dispatcher actions.

**Acceptance criteria:**
- [ ] Alert stores organization, vehicle, optional vehicle group, source type/event ID, title, severity, status, timestamp, coordinates, and lifecycle actor/timestamps.
- [ ] Supported statuses include `Open`, `Acknowledged`, and `Resolved`.
- [ ] Supported source type includes geofence event.
- [ ] Domain methods enforce valid acknowledge/resolve transitions.

**Verification:**
- [ ] Domain tests cover create, acknowledge, resolve, idempotent no-op or invalid transition behavior.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Domain/Alerts/*`
- `tests/Fleety.Domain.Tests/Alerts/*`

**Estimated scope:** Medium

## Task 2: Add alert repository contracts, DTOs, and services

**Description:** Add application-layer alert query/action contracts and services without coupling to EF or Web.

**Acceptance criteria:**
- [ ] Alert list query supports status, vehicle group, vehicle, source type, from/to, and limit filters.
- [ ] Alert read DTO includes vehicle/geofence/source context needed by UI.
- [ ] Alert action service enforces organization and vehicle-group authorization before acknowledge/resolve.
- [ ] Acknowledge/resolve writes audit records.

**Verification:**
- [ ] Application tests cover filtering request validation and authorization/action behavior with fakes.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Application/Alerts/*`
- `tests/Fleety.Application.Tests/Alerts/*`

**Estimated scope:** Medium

## Task 3: Add EF persistence and migration

**Description:** Persist alerts and expose authorized alert read projections through infrastructure.

**Acceptance criteria:**
- [ ] `fleety.alerts` stores alert fields and source traceability.
- [ ] Unique index prevents duplicate alerts for the same organization/source type/source event ID.
- [ ] Alert read repository joins vehicle and geofence context where available.
- [ ] Migration is discoverable by EF.

**Verification:**
- [ ] Infrastructure tests cover persistence, unique source constraint, organization filtering, and vehicle-group narrowing.

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/*`
- `src/Fleety.Infrastructure/Alerts/*`
- `tests/Fleety.Infrastructure.Tests/Alerts/*`

**Estimated scope:** Medium

## Task 4: Add geofence alert creation processor

**Description:** Add a processor that converts persisted geofence events into open alerts.

**Acceptance criteria:**
- [ ] Processor creates one open alert per geofence event.
- [ ] Alert title/message includes entered/exited, geofence name/category, and vehicle plate when available.
- [ ] Processor is idempotent for source event ID.
- [ ] Processor does not create alerts for unsupported source events.

**Verification:**
- [ ] Focused processing/application tests cover entered/exited creation and duplicate suppression.

**Dependencies:** Tasks 1-3

**Files likely touched:**
- `src/Fleety.Application/Alerts/*`
- `src/Fleety.Processing/Alerts/*`
- `tests/Fleety.Processing.Tests/Alerts/*`

**Estimated scope:** Medium

## Task 5: Wire alert creation into telemetry ingestion

**Description:** Invoke geofence alert creation after geofence processing persists events and before or after realtime publication.

**Acceptance criteria:**
- [ ] Accepted telemetry that returns geofence events creates alerts.
- [ ] No alerts are created for rejected or duplicate telemetry.
- [ ] Existing `GeofenceEventOccurred` publishing still receives the same persisted events.
- [ ] Alert creation failure fails the accepted telemetry transaction path explicitly rather than silently dropping alerts.

**Verification:**
- [ ] E2E ingestion tests cover accepted geofence event alert creation and duplicate telemetry no-op behavior.

**Dependencies:** Task 4

**Files likely touched:**
- `src/Fleety.Ingestion/Http/HttpTelemetryIngestionService.cs`
- `tests/Fleety.E2E.Tests/Api/HttpTelemetryIngestionEndpointTests.cs`

**Estimated scope:** Small

## Task 6: Add ingestion and processing tests

**Description:** Strengthen coverage around alert creation edge cases and preserve existing geofence event behavior.

**Acceptance criteria:**
- [ ] Tests cover first observation no alert.
- [ ] Tests cover entered/exited alert creation.
- [ ] Tests cover repeated state and out-of-order telemetry no alert.
- [ ] Tests cover duplicate source event suppression.

**Verification:**
- [ ] Processing and E2E test projects pass.

**Dependencies:** Tasks 4-5

**Files likely touched:**
- `tests/Fleety.Processing.Tests/Geofences/*`
- `tests/Fleety.Processing.Tests/Alerts/*`
- `tests/Fleety.E2E.Tests/Api/*`

**Estimated scope:** Small

## Task 7: Add alert list and status action APIs

**Description:** Expose alert list, acknowledge, and resolve endpoints through Web.

**Acceptance criteria:**
- [ ] `GET /api/alerts` lists authorized alerts with filters.
- [ ] `POST /api/alerts/{alertId}/acknowledge` acknowledges an authorized open alert.
- [ ] `POST /api/alerts/{alertId}/resolve` resolves an authorized open or acknowledged alert.
- [ ] Unauthorized vehicle-group users cannot see or mutate restricted alerts.

**Verification:**
- [ ] E2E API tests cover list, filters, status actions, and authorization narrowing.

**Dependencies:** Tasks 2-3

**Files likely touched:**
- `src/Fleety.Web/Api/*`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/*`

**Estimated scope:** Medium

## Task 8: Add protected `/alerts` UI

**Description:** Build the dispatcher alert list page with filters and simple status actions.

**Acceptance criteria:**
- [ ] `/alerts` appears in primary navigation.
- [ ] Page shows status, vehicle group, vehicle/source/date filters.
- [ ] Page lists alert status, severity, source, vehicle, geofence, timestamp, and location.
- [ ] Open alerts can be acknowledged and open/acknowledged alerts can be resolved.
- [ ] Empty/loading/error states are present.

**Verification:**
- [ ] UI smoke test asserts authenticated render and core markup.

**Dependencies:** Task 7

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/Alerts.razor`
- `src/Fleety.Web/Components/Layout/NavMenu.razor` or equivalent navigation file
- `src/Fleety.Web/wwwroot/app.css`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

## Task 9: Add UI/API smoke coverage

**Description:** Add end-to-end smoke tests for the alert page and action workflows.

**Acceptance criteria:**
- [ ] Anonymous users are rejected from `/alerts`.
- [ ] Authenticated users can render `/alerts`.
- [ ] API action tests prove acknowledge/resolve state changes.
- [ ] Vehicle-group restricted users cannot mutate alerts outside their groups.

**Verification:**
- [ ] E2E tests pass.

**Dependencies:** Tasks 7-8

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Ui/*`
- `tests/Fleety.E2E.Tests/Api/*`

**Estimated scope:** Small

## Task 10: Update docs and project memory

**Description:** Record the alert foundation and clarify deferred alert features.

**Acceptance criteria:**
- [ ] `context.md` records Slice 32 completion.
- [ ] `docs/architecture-context.md` records alert persistence and workflow.
- [ ] `docs/next-iteration-context.md` points next focus to alert rules/notifications or hysteresis.
- [ ] `docs/user-manual.md` explains `/alerts` usage.
- [ ] `tasks/slice-32-todo.md` is updated.

**Verification:**
- [ ] Docs consistently describe geofence alert workflow implemented, while configurable rules, notifications, assignments, notes, schedules, and hysteresis remain deferred.

**Dependencies:** Tasks 1-9

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-32-todo.md`

**Estimated scope:** Small

## Task 11: Run final verification and runtime smoke

**Description:** Run focused tests, full Release verification, migrations, and a lightweight runtime check.

**Acceptance criteria:**
- [ ] Focused domain/application/infrastructure/E2E tests pass.
- [ ] Release build succeeds with zero warnings.
- [ ] Full Release suite passes.
- [ ] Local migrations apply cleanly.
- [ ] Signed-in `/alerts` returns `200`.

**Verification:**
- [ ] Commands listed in the Complete checkpoint pass.

**Dependencies:** Tasks 1-10

**Files likely touched:**
- None expected beyond fixes revealed by verification.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Alert workflow becomes too broad. | High | Limit Slice 32 to geofence-event alerts and simple acknowledge/resolve status changes. |
| Duplicate alerts spam dispatchers. | High | Enforce unique source event IDs and idempotent processor behavior. |
| Restricted users can see unauthorized alerts. | High | Reuse vehicle-group authorization in read and action services; test restricted access. |
| Alert creation complicates telemetry ingestion transactions. | Medium | Publish/create only from persisted geofence events and keep source traceability explicit. |
| Migration generation blocked by disk/tooling state. | Medium | Keep generated outputs out of default paths where possible; manually add migration only if EF CLI is blocked. |

## Open Questions

- Should all geofence entered/exited events create alerts by default? Recommended for Slice 32: yes, until configurable rules exist.
- Should resolving require an acknowledgement first? Recommended: no, allow direct resolve for operational speed.
- Should alerts be delivered in realtime immediately? Recommended: no, persist and list first; realtime alert push can follow.
- Should alert notes and assignment be included? Recommended: no, separate slice after basic lifecycle is proven.

## Parallelization Opportunities

- Domain/application contracts and UI sketching can proceed in parallel after DTO names are fixed.
- API and UI tests can be drafted after endpoint names are chosen.
- Documentation can proceed after final labels and deferred scope are confirmed.
