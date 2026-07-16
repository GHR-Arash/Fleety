# Slice 38 Plan: Overspeed Alert Rules

## Overview

Add the first non-geofence alert rule type: overspeed. Dispatchers/admins should be able to configure an active alert rule for one or more vehicle groups with a speed threshold. When accepted telemetry for a covered vehicle exceeds the threshold, Fleety should create an alert using the existing alert workflow, suppression window, list, acknowledge, and resolve behavior.

## Current Context

- Alert rules already exist for geofence events.
- Alerts already support organization, vehicle, vehicle group, source type/event ID, optional telemetry source ID, severity, timestamp, coordinates, suppression, acknowledgement, and resolution.
- Accepted telemetry already flows through latest state, trips, geofences, geofence alert creation, realtime geofence publishing, and live tracking updates.
- Alert rule APIs and UI currently assume geofence event fields.

## Architecture Decisions

- Add `Overspeed` as a supported `AlertRuleType`.
- Store overspeed threshold directly on `AlertRule` as nullable `SpeedThresholdKph`.
- Keep `GeofenceEventMode` meaningful only for geofence event rules.
- Add a telemetry-sourced alert source type, likely `TelemetryOverspeed`.
- Evaluate overspeed alerts from accepted telemetry after telemetry persistence and vehicle context resolution.
- Reuse existing alert suppression semantics: active open/acknowledged alerts for the same rule, vehicle, source type, and event-time window suppress duplicates.
- Do not add notifications, schedules, assignment, notes, or idle/offline rules in this slice.

## Task List

### Phase 1: Domain And Persistence Foundation

- [ ] Task 1: Extend alert rule domain for overspeed thresholds.
- [ ] Task 2: Add EF persistence and migration for overspeed rule fields/source support.

### Checkpoint: Foundation

- [ ] Domain tests cover geofence and overspeed validation.
- [ ] EF mapping/migration tests or migration model checks pass.

### Phase 2: Rule API And Read Models

- [ ] Task 3: Extend alert rule DTOs/service validation for overspeed create/update.
- [ ] Task 4: Extend alert rule repository queries for active overspeed rules by vehicle group.

### Checkpoint: API Contract

- [ ] Application tests cover create/update/list/detail behavior for overspeed rules.
- [ ] E2E API tests prove overspeed rules can be managed through `/api/alert-rules`.

### Phase 3: Telemetry Evaluation

- [ ] Task 5: Add an overspeed alert creator/evaluator in `Fleety.Processing.Alerts`.
- [ ] Task 6: Wire overspeed evaluation into HTTP telemetry ingestion after accepted telemetry is saved and vehicle context is known.

### Checkpoint: Processing

- [ ] Processing tests cover threshold matching, no alert at/below threshold, vehicle-group scope, inactive rules, and suppression.
- [ ] Ingestion/E2E tests prove accepted overspeed telemetry creates an alert.

### Phase 4: User-Facing Surface And Docs

- [ ] Task 7: Update alert rule UI to support overspeed fields without breaking geofence rules.
- [ ] Task 8: Update user-facing docs and current context.

### Checkpoint: Complete

- [ ] Full test suite passes.
- [ ] Alert rule UI supports both geofence and overspeed rule creation/editing.
- [ ] Existing geofence alert behavior still passes unchanged.

## Task Details

### Task 1: Extend Alert Rule Domain

**Description:** Add overspeed as a supported rule type and let alert rules store/validate a speed threshold in kph.

**Acceptance criteria:**
- [ ] `AlertRuleTypes` supports `Overspeed`.
- [ ] Overspeed rules require a positive `SpeedThresholdKph`.
- [ ] Geofence event rules continue to require supported geofence event mode.
- [ ] Existing geofence rule tests still pass.

**Verification:**
- [ ] `dotnet test tests\Fleety.Domain.Tests\Fleety.Domain.Tests.csproj --filter AlertRule`

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Domain/Alerts/AlertRule.cs`
- `src/Fleety.Domain/Alerts/AlertRuleTypes.cs`
- `tests/Fleety.Domain.Tests/Alerts/AlertRuleTests.cs`

**Estimated scope:** Medium

### Task 2: Add Persistence And Migration

**Description:** Persist overspeed threshold and update EF metadata/migration for the alert rule table.

**Acceptance criteria:**
- [ ] `fleety.alert_rules` has nullable overspeed threshold storage.
- [ ] Existing rows remain valid.
- [ ] EF mapping includes the new property.

**Verification:**
- [ ] `dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --filter AlertRule`
- [ ] `.\scripts\ef.ps1 migrations list --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/*`
- `tests/Fleety.Infrastructure.Tests/Alerts/AlertRuleRepositoryTests.cs`

**Estimated scope:** Medium

### Task 3: Extend Alert Rule API Contract

**Description:** Update DTOs and service validation so clients can create/update overspeed rules with threshold speed.

**Acceptance criteria:**
- [ ] Alert rule DTOs expose `SpeedThresholdKph`.
- [ ] Create/update accepts overspeed thresholds.
- [ ] Geofence event rules remain backward compatible.
- [ ] Validation errors are controlled application errors.

**Verification:**
- [ ] `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --filter AlertRuleService`
- [ ] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter AlertRulesEndpoint`

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `src/Fleety.Application/Alerts/AlertRuleDtos.cs`
- `src/Fleety.Application/Alerts/AlertRuleService.cs`
- `src/Fleety.Web/Api/AlertRulesEndpoint.cs`
- `tests/Fleety.Application.Tests/Alerts/AlertRuleServiceTests.cs`
- `tests/Fleety.E2E.Tests/Api/AlertRulesEndpointTests.cs`

**Estimated scope:** Medium

### Task 4: Add Active Overspeed Rule Query

**Description:** Add repository support to fetch active overspeed rules assigned to a vehicle group.

**Acceptance criteria:**
- [ ] Repository returns only active overspeed rules for the vehicle group.
- [ ] Inactive/archived/geofence rules are excluded.
- [ ] Organization isolation is enforced.

**Verification:**
- [ ] `dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --filter AlertRuleRepository`

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `src/Fleety.Application/Alerts/IAlertRuleRepository.cs`
- `src/Fleety.Infrastructure/Alerts/AlertRuleRepository.cs`
- `tests/Fleety.Infrastructure.Tests/Alerts/AlertRuleRepositoryTests.cs`

**Estimated scope:** Small

### Task 5: Add Overspeed Alert Creator

**Description:** Create telemetry-based overspeed alerts using active overspeed rules, vehicle group context, severity, source telemetry ID, coordinates, and suppression.

**Acceptance criteria:**
- [ ] Telemetry above threshold creates an open alert.
- [ ] Telemetry at or below threshold creates no alert.
- [ ] Missing speed creates no alert.
- [ ] Inactive rules and wrong vehicle group rules create no alert.
- [ ] Suppression skips duplicate active alerts in the configured window.

**Verification:**
- [ ] `dotnet test tests\Fleety.Processing.Tests\Fleety.Processing.Tests.csproj --filter Overspeed`

**Dependencies:** Tasks 1-4

**Files likely touched:**
- `src/Fleety.Application/Alerts/IOverspeedAlertCreator.cs`
- `src/Fleety.Processing/Alerts/OverspeedAlertCreator.cs`
- `src/Fleety.Domain/Alerts/AlertSourceTypes.cs`
- `tests/Fleety.Processing.Tests/Alerts/OverspeedAlertCreatorTests.cs`

**Estimated scope:** Medium

### Task 6: Wire Telemetry Ingestion

**Description:** Invoke overspeed alert evaluation for each accepted telemetry record after vehicle context is available.

**Acceptance criteria:**
- [ ] Accepted telemetry above a configured threshold creates an alert.
- [ ] Duplicate telemetry idempotency still prevents duplicate processing.
- [ ] Existing latest-state, trip, geofence, geofence alert, and live publishing behavior remains intact.

**Verification:**
- [ ] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter HttpTelemetryIngestionEndpoint`

**Dependencies:** Task 5

**Files likely touched:**
- `src/Fleety.Ingestion/Http/HttpTelemetryIngestionService.cs`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/HttpTelemetryIngestionEndpointTests.cs`

**Estimated scope:** Medium

### Task 7: Update Alert Rule UI

**Description:** Let users choose between geofence event and overspeed rule types and show only fields relevant to the selected type.

**Acceptance criteria:**
- [ ] `/alert-rules` can create and edit overspeed rules.
- [ ] Overspeed threshold input is visible for overspeed rules.
- [ ] Geofence event mode remains visible for geofence rules.
- [ ] Rule list/detail clearly shows the rule type and threshold where relevant.

**Verification:**
- [ ] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter RegistryPagesTests`

**Dependencies:** Tasks 1-6

**Files likely touched:**
- `src/Fleety.Web/Components/Pages/AlertRules.razor`
- `tests/Fleety.E2E.Tests/Ui/RegistryPagesTests.cs`

**Estimated scope:** Medium

### Task 8: Update Docs And Context

**Description:** Document overspeed alert rule behavior in the user manual and project context.

**Acceptance criteria:**
- [ ] User manual explains overspeed rules and suppression.
- [ ] Architecture and next-iteration context reflect telemetry-based alert evaluation.
- [ ] Remaining limitations still list idle/offline rules, notifications, assignment, notes, schedules.

**Verification:**
- [ ] Documentation review.
- [ ] `git diff --check`

**Dependencies:** Tasks 1-7

**Files likely touched:**
- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`

**Estimated scope:** Small

## Risks And Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Alert rule model is currently geofence-centered | Medium | Make geofence event mode conditional by rule type and keep geofence tests intact. |
| Duplicate overspeed alerts could be noisy | High | Reuse existing suppression window behavior for same rule/vehicle/source type. |
| UI becomes confusing with rule-specific fields | Medium | Use rule-type-specific controls and hide irrelevant fields. |
| Migration generation may be blocked by package/network state | Medium | Try repo EF script first; if blocked, follow existing manually added migration pattern and verify migration discovery. |

## Open Questions

- Should overspeed threshold use raw `SpeedKph` only, or later support speed limits by road/geofence? This slice assumes raw telemetry speed only.
- Should alert fire only once per continuous overspeed episode? This slice uses suppression windows; continuous episode state is deferred.
- Should the UI expose threshold units as kph only? This slice uses kph because telemetry stores `SpeedKph`.
