# Slice 35 Plan: Alert Rule Evaluation and Suppression

## Overview

Make geofence alert creation use the configurable alert rules added in Slice 34. This slice links created alerts to the matching alert rule, creates alerts only for active matching rules assigned to the vehicle's group, and suppresses duplicate active alerts within each rule's configured suppression window.

## Goals

- Add optional `AlertRuleId` traceability to alerts and alert read DTOs.
- Query active geofence alert rules for a telemetry event's organization and vehicle group.
- Match geofence events against rule event modes: `Entered`, `Exited`, `EnteredOrExited`.
- Create geofence alerts only when a matching active rule exists.
- Apply each rule's `SuppressionWindowSeconds` before creating an alert.
- Preserve source-event idempotency so a single geofence event cannot create duplicates on retries.

## Non-Goals

- Overspeed, idle, or offline rule evaluation.
- Alert rule UI.
- Alert assignment, notes, escalation, notifications, delivery retries, or schedules.
- Closing/resolving older alerts automatically.
- GPS-noise geofence boundary debounce.

## Architecture Decisions

- Store `Alert.AlertRuleId` as nullable so existing geofence alerts and future non-rule/system alerts remain valid.
- Suppression is scoped by organization, alert rule, vehicle, geofence, source type, and active alert status (`Open` or `Acknowledged`).
- A suppression window of `0` means no suppression beyond source-event idempotency.
- If multiple active rules match one event, create one alert per rule unless each rule suppresses independently.
- Keep geofence event persistence and realtime publishing behavior unchanged; only alert creation changes.

## Task List

### Phase 1: Alert Schema and Read Model

#### Task 1: Add alert rule link to alerts

**Description:** Add nullable `AlertRuleId` to `Alert`, EF mapping, migration, read model, and DTOs.

**Acceptance criteria:**
- [ ] `Alert` can be created with or without an alert rule ID.
- [ ] `fleety.alerts` gets nullable `AlertRuleId`.
- [ ] Alert list/read DTOs expose `AlertRuleId`.
- [ ] Existing alert tests and endpoint responses remain compatible.

**Verification:**
- [ ] Domain tests cover alert creation with rule ID.
- [ ] Infrastructure tests cover projection of rule ID.
- [ ] EF migration is generated with `scripts/ef.ps1 migrations add AddAlertRuleLinks`.

**Dependencies:** None.

**Files likely touched:**
- `src/Fleety.Domain/Alerts/Alert.cs`
- `src/Fleety.Application/Alerts/AlertDtos.cs`
- `src/Fleety.Application/Alerts/AlertQueryRows.cs`
- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/*`
- alert tests

**Estimated scope:** Medium.

### Phase 2: Rule Matching and Suppression Queries

#### Task 2: Add alert-rule evaluation repository query

**Description:** Extend alert rule repository behavior or add a processing-specific query to load active geofence rules assigned to a vehicle group.

**Acceptance criteria:**
- [ ] Query returns active, non-archived geofence rules for the organization and vehicle group.
- [ ] Query includes vehicle-group assignments.
- [ ] Query is efficient enough for ingestion path use.

**Verification:**
- [ ] Infrastructure test verifies active/inactive/archive/type/group filtering.

**Dependencies:** Task 1 can be parallelized conceptually, but implementation should follow it to keep compile state simple.

**Files likely touched:**
- `src/Fleety.Application/Alerts/IAlertRuleRepository.cs`
- `src/Fleety.Infrastructure/Alerts/AlertRuleRepository.cs`
- `tests/Fleety.Infrastructure.Tests/Alerts/AlertRuleRepositoryTests.cs`

**Estimated scope:** Small.

#### Task 3: Add active alert suppression query

**Description:** Add repository support to detect recent active alerts for the same organization/rule/vehicle/geofence/source type within the suppression window.

**Acceptance criteria:**
- [ ] Suppression ignores resolved alerts.
- [ ] Suppression considers `Open` and `Acknowledged` alerts active.
- [ ] Suppression is scoped to the specific alert rule, vehicle, geofence, and source type.
- [ ] Suppression window compares against `OccurredAt`.

**Verification:**
- [ ] Infrastructure tests cover active suppressed, resolved not suppressed, outside-window not suppressed, and different rule/vehicle/geofence not suppressed.

**Dependencies:** Task 1.

**Files likely touched:**
- `src/Fleety.Application/Alerts/IAlertRepository.cs`
- `src/Fleety.Infrastructure/Alerts/AlertRepository.cs`
- `tests/Fleety.Infrastructure.Tests/Alerts/*`

**Estimated scope:** Medium.

### Phase 3: Processing Behavior

#### Task 4: Apply rules in `GeofenceAlertCreator`

**Description:** Update geofence alert creation to load matching active rules for each event's vehicle group, match event mode, apply suppression, and create rule-linked alerts.

**Acceptance criteria:**
- [ ] No active matching rule means no alert.
- [ ] Entered rules match entered events only.
- [ ] Exited rules match exited events only.
- [ ] EnteredOrExited rules match both transitions.
- [ ] Alert severity comes from the rule.
- [ ] Alert title includes vehicle/geofence context as today.
- [ ] Existing source-event idempotency remains in place.

**Verification:**
- [ ] Processing tests cover rule match, no match, mode mismatch, suppression, and multiple matching rules.
- [ ] Ingestion E2E tests verify accepted telemetry invokes rule-driven alert creation without breaking realtime geofence publishing.

**Dependencies:** Tasks 1-3.

**Files likely touched:**
- `src/Fleety.Processing/Alerts/GeofenceAlertCreator.cs`
- `tests/Fleety.Processing.Tests/Alerts/GeofenceAlertCreatorTests.cs`
- `tests/Fleety.E2E.Tests/Api/HttpTelemetryIngestionEndpointTests.cs`

**Estimated scope:** Medium.

### Checkpoint: Rule Evaluation

- [ ] Domain focused tests pass.
- [ ] Infrastructure focused tests pass.
- [ ] Processing focused tests pass.
- [ ] E2E focused tests pass.

### Phase 4: Documentation and Verification

#### Task 5: Update docs and project memory

**Description:** Document that configured geofence alert rules now drive alert creation and suppression.

**Acceptance criteria:**
- [ ] `docs/user-manual.md` explains rule-driven geofence alert creation and suppression window behavior.
- [ ] `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `context.md` reflect current rule evaluation state.
- [ ] `tasks/slice-35-todo.md` records final verification.

**Verification:**
- [ ] Release build passes.
- [ ] Full Release suite passes.

**Dependencies:** Tasks 1-4.

**Files likely touched:**
- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/slice-35-todo.md`

**Estimated scope:** Small.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Ingestion behavior changes from unconditional alerts to rule-driven alerts | High | Add explicit tests for no-rule no-alert and matching-rule alert creation; document behavior clearly. |
| Suppression scope may be too broad or too narrow | Medium | Scope by rule, vehicle, geofence, source type, and active status; add regression tests for each dimension. |
| Multiple matching rules may surprise users | Low | Keep one alert per matching rule for traceability and future routing; document this behavior. |
| Existing tests assumed unconditional geofence alerts | Medium | Update tests to seed alert rules where alert creation is expected. |

## Verification Plan

```powershell
dotnet test tests\Fleety.Domain.Tests\Fleety.Domain.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice35-domain\
dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice35-infra\
dotnet test tests\Fleety.Processing.Tests\Fleety.Processing.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice35-processing\
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice35-e2e\
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice35\
dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice35\
```

## Open Questions

- None for this slice. Overspeed/offline/idle rule evaluation and notification delivery remain later work.
