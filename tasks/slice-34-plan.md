# Slice 34 Plan: Alert Rule Management Foundation

## Overview

Add the backend foundation for configurable alert rules before changing alert evaluation. This slice introduces organization-scoped alert rule storage, application services, authenticated APIs, and tests for managing geofence alert rules with suppression windows and vehicle-group scope. Evaluation of rules during ingestion is intentionally deferred to the next slice so this change stays reviewable.

## Goals

- Persist alert rules with organization, name, type, severity, status, vehicle-group scope, and suppression window.
- Support geofence event rule configuration for `GeofenceEntered`, `GeofenceExited`, or both.
- Enforce organization isolation and vehicle-group authorization on rule management.
- Expose authenticated alert rule list/create/detail/update/status APIs.
- Keep existing geofence alert creation behavior unchanged until rule evaluation is implemented.

## Non-Goals

- Applying alert rules during telemetry ingestion.
- Suppressing duplicate alerts from configured windows.
- Overspeed, excessive idle, or offline rule evaluation.
- Alert assignment, notes, escalation, notification delivery, delivery retries, or CSV export.
- Alert rule UI.

## Architecture Decisions

- Add `AlertRule` under `Fleety.Domain.Alerts` as the source of configurable alert behavior.
- Scope Slice 34 rule type support to geofence events because geofence events are the only alert source currently producing alerts.
- Store assigned vehicle groups in a join table, matching geofence assignment patterns.
- Keep thresholds/schedules out of the first schema except fields required for geofence event matching and suppression. Overspeed/offline/idle can add typed configuration later.
- Use application services for validation and authorization; APIs remain thin endpoint adapters.

## Task List

### Phase 1: Domain and Persistence

#### Task 1: Add alert rule domain model

**Description:** Add `AlertRule`, IDs, statuses, types, and geofence event matching configuration. Validate name, status, severity, rule type, suppression window, and at least one assigned vehicle group.

**Acceptance criteria:**
- [ ] Alert rules require non-empty name, supported type, supported severity, supported status, and at least one vehicle group.
- [ ] Geofence event rules support entered, exited, or both transition matching.
- [ ] Suppression window must be zero or positive and capped to a practical maximum.

**Verification:**
- [ ] Domain tests cover valid geofence rule creation and invalid name/type/status/suppression/group cases.

**Dependencies:** None.

**Files likely touched:**
- `src/Fleety.Domain/Alerts/*`
- `tests/Fleety.Domain.Tests/Alerts/*`

**Estimated scope:** Medium.

#### Task 2: Add EF persistence and migration

**Description:** Map alert rules to PostgreSQL with a vehicle-group assignment join table and add an EF migration.

**Acceptance criteria:**
- [ ] `fleety.alert_rules` stores organization, name, type, severity, status, geofence event mode, suppression window, timestamps.
- [ ] `fleety.alert_rule_vehicle_group_assignments` stores rule-to-group scope.
- [ ] Useful indexes exist for organization/type/status and vehicle-group scoped reads.

**Verification:**
- [ ] Infrastructure tests verify persistence, assignment projection, and organization isolation.
- [ ] EF migration is generated with `scripts/ef.ps1`.

**Dependencies:** Task 1.

**Files likely touched:**
- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/*`
- `tests/Fleety.Infrastructure.Tests/*`

**Estimated scope:** Medium.

### Phase 2: Application and API

#### Task 3: Add alert rule application service

**Description:** Add DTOs, repository contracts, and `AlertRuleService` for list/detail/create/update/status operations with organization and vehicle-group authorization.

**Acceptance criteria:**
- [ ] List returns only authorized rules.
- [ ] Create/update validates all vehicle groups exist and are accessible.
- [ ] Status changes support active/inactive/archive semantics consistent with existing registry patterns.
- [ ] Application errors use existing `ApplicationError` conventions.

**Verification:**
- [ ] Application tests cover create, update, unauthorized vehicle group, missing group, status change, and list narrowing.

**Dependencies:** Tasks 1-2.

**Files likely touched:**
- `src/Fleety.Application/Alerts/*`
- `tests/Fleety.Application.Tests/Alerts/*`

**Estimated scope:** Medium.

#### Task 4: Add alert rule APIs

**Description:** Expose authenticated endpoints for alert rule management.

**Acceptance criteria:**
- [ ] `GET /api/alert-rules`
- [ ] `POST /api/alert-rules`
- [ ] `GET /api/alert-rules/{alertRuleId}`
- [ ] `PATCH /api/alert-rules/{alertRuleId}`
- [ ] `PATCH /api/alert-rules/{alertRuleId}/status`
- [ ] Endpoints map validation/conflict/not-found errors consistently.

**Verification:**
- [ ] E2E tests cover unauthenticated rejection, create/list/detail/update/status, and restricted vehicle-group behavior.

**Dependencies:** Task 3.

**Files likely touched:**
- `src/Fleety.Web/Api/*`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/*`

**Estimated scope:** Medium.

### Checkpoint: Backend Rule Management

- [ ] Domain focused tests pass.
- [ ] Application focused tests pass.
- [ ] Infrastructure focused tests pass.
- [ ] E2E focused tests pass.

### Phase 3: Documentation and Verification

#### Task 5: Update docs and project memory

**Description:** Document current alert rule management behavior and explicitly note that rule evaluation/suppression is deferred to the next slice.

**Acceptance criteria:**
- [ ] `docs/user-manual.md` includes alert rule API usage.
- [ ] `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `context.md` reflect the new foundation.
- [ ] `tasks/slice-34-todo.md` records final verification.

**Verification:**
- [ ] Release build passes.
- [ ] Full Release suite passes.

**Dependencies:** Tasks 1-4.

**Files likely touched:**
- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/slice-34-todo.md`

**Estimated scope:** Small.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Rule schema becomes too generic too early | Medium | Scope to geofence event rules and add later typed configuration when overspeed/offline rules are implemented. |
| Authorization through assigned groups is subtle | High | Mirror existing vehicle-group authorization patterns and add restricted-user tests. |
| Rule management without evaluation may confuse users | Low | Document that rules are configurable but not active in processing until the next slice. |
| Migration churn | Medium | Generate one focused migration and avoid evaluation/suppression schema changes until Slice 35. |

## Verification Plan

```powershell
dotnet test tests\Fleety.Domain.Tests\Fleety.Domain.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice34-domain\
dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice34-app\
dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice34-infra\
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice34-e2e\
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice34\
dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice34\
```

## Open Questions

- None for this slice. Notification channels, active schedules, and non-geofence alert rule types remain intentionally deferred.
