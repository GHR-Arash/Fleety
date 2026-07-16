# Slice 33 Plan: Alert Workflow Review Hardening

## Overview

Fix the Slice 32 review findings before starting new alert features. This slice keeps the public alert workflow stable, corrects historical alert authorization/filtering, turns invalid lifecycle calls into controlled API responses, and adds regression tests for the edge cases found during review.

## Goals

- Alert list filters and restricted-user authorization must use the alert's stored vehicle-group context, not the vehicle's current group.
- Alert action APIs must return controlled errors for invalid lifecycle transitions instead of throwing unhandled exceptions.
- Repeated no-op alert actions must not create misleading audit records.
- Regression coverage must prove the behavior across application, infrastructure, and API layers.

## Non-Goals

- Configurable alert rules.
- Notifications.
- Alert assignment, notes, escalation, or schedules.
- Geofence hysteresis/debounce.
- Schema changes or new migrations.

## Architecture Decisions

- Keep `Alert.VehicleGroupId` as the historical authorization context for alert reads and actions.
- Keep `Alert` lifecycle rules in the domain, but translate invalid transitions at the application boundary.
- Treat repeated acknowledge/resolve calls as idempotent no-ops that return the current alert state without writing audit records.
- Preserve existing API shape; only error mapping changes for invalid transitions.

## Task List

### Phase 1: Authorization Correctness

#### Task 1: Fix alert read vehicle-group filtering

**Description:** Update alert read filtering so `VehicleGroupId` filters and restricted-user scope compare against `Alert.VehicleGroupId`, preserving event-time authorization even if the vehicle changes groups later.

**Acceptance criteria:**
- [ ] `AlertReadRepository.ListAsync` filters by `row.Alert.VehicleGroupId`.
- [ ] Existing projection still includes the current vehicle plate and context.
- [ ] No public DTO shape changes.

**Verification:**
- [ ] Add infrastructure regression test where alert snapshot group differs from current vehicle group.
- [ ] `dotnet test tests/Fleety.Infrastructure.Tests/Fleety.Infrastructure.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice33-infra\`

**Dependencies:** None.

**Files likely touched:**
- `src/Fleety.Infrastructure/Alerts/AlertReadRepository.cs`
- `tests/Fleety.Infrastructure.Tests/Alerts/AlertReadRepositoryTests.cs`

**Estimated scope:** Small.

### Phase 2: Lifecycle Error Handling

#### Task 2: Add controlled invalid-transition result

**Description:** Update `AlertActionService` so invalid domain lifecycle operations, especially acknowledging a resolved alert, return an application error instead of bubbling an exception.

**Acceptance criteria:**
- [ ] Acknowledge resolved alert returns a failure result.
- [ ] API maps that failure to a non-500 response, preferably `409 Conflict`.
- [ ] Alert state is unchanged on invalid transition.
- [ ] No audit record is written for invalid transition.

**Verification:**
- [ ] Add application test for acknowledge-resolved.
- [ ] Add E2E API test for acknowledge-resolved response status.
- [ ] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice33-app\`
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice33-e2e\`

**Dependencies:** None.

**Files likely touched:**
- `src/Fleety.Application/Alerts/AlertActionService.cs`
- `src/Fleety.Web/Api/AlertsEndpoint.cs`
- `tests/Fleety.Application.Tests/Alerts/AlertActionServiceTests.cs`
- `tests/Fleety.E2E.Tests/Api/AlertsEndpointTests.cs`

**Estimated scope:** Medium.

#### Task 3: Make no-op alert actions audit-clean

**Description:** Ensure repeated acknowledge or repeated resolve returns the current alert state without writing another audit record or forcing unnecessary persistence.

**Acceptance criteria:**
- [ ] Repeated acknowledge of an acknowledged alert succeeds with acknowledged status.
- [ ] Repeated resolve of a resolved alert succeeds with resolved status.
- [ ] No additional audit record is written for either no-op.
- [ ] Save calls are avoided when nothing changed, where practical.

**Verification:**
- [ ] Add application tests for repeated acknowledge and repeated resolve.
- [ ] Existing API action tests continue to pass.

**Dependencies:** Task 2.

**Files likely touched:**
- `src/Fleety.Application/Alerts/AlertActionService.cs`
- `tests/Fleety.Application.Tests/Alerts/AlertActionServiceTests.cs`

**Estimated scope:** Small.

### Checkpoint: Alert Hardening

- [ ] Infrastructure focused tests pass.
- [ ] Application focused tests pass.
- [ ] E2E focused tests pass.
- [ ] Release build passes.
- [ ] Full Release suite passes.

### Phase 3: Documentation and Memory

#### Task 4: Update project memory

**Description:** Record the corrected alert authorization/lifecycle behavior and verification result so future alert-rule work starts from the accurate state.

**Acceptance criteria:**
- [ ] `context.md` notes Slice 33 hardening result.
- [ ] `docs/next-iteration-context.md` notes corrected alert authorization and lifecycle behavior.
- [ ] `tasks/slice-33-todo.md` reflects completed verification.

**Verification:**
- [ ] Documentation is concise and current.

**Dependencies:** Tasks 1-3.

**Files likely touched:**
- `context.md`
- `docs/next-iteration-context.md`
- `tasks/slice-33-todo.md`

**Estimated scope:** Small.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Changing read filtering could alter visible historical alerts | Medium | Add explicit snapshot-group/current-group regression coverage. |
| Error mapping could diverge from existing API conventions | Low | Use existing `ApplicationResult` error codes and minimal endpoint mapping. |
| No-op action semantics may be ambiguous | Low | Treat no-op action as idempotent success but audit only real transitions. |

## Verification Plan

```powershell
dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice33-infra\
dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice33-app\
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice33-e2e\
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice33\
dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice33\
```

## Open Questions

- None. The review findings define the slice scope.
