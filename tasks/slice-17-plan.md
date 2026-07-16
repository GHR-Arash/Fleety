# Slice 17 Plan: Trip Recalculation Foundation

## Overview

Add the first trip recalculation workflow as an authenticated, organization-scoped, auditable API surface. This slice records an operator's recalculation request and returns the current authorized trip detail, but does not mutate stored trips or replay telemetry yet. The goal is to establish the public contract and audit behavior required by Phase 2 while avoiding premature historical rewrite semantics.

## Scope

- Add `POST /api/trips/{tripId}/recalculate`.
- Add an application service that authorizes the trip through existing trip history access rules.
- Append an audit record for successful recalculation requests.
- Return the current trip detail after the audit record is queued.
- Add tests for authentication, authorization, not found behavior, audit writing, and endpoint shape.
- Update project context and user-facing docs after implementation.

## Out of Scope

- Rebuilding trips from telemetry history.
- Replacing or deleting existing trip rows.
- Recomputing route points, distance, or duration.
- Background job execution, queueing, retry, or progress tracking.
- UI controls for recalculation.

## Architecture Decisions

- Reuse `TripHistoryService.GetAsync` for trip existence, organization isolation, and vehicle-group authorization.
- Introduce a small `TripRecalculationService` in `Fleety.Application.Trips` rather than placing audit logic in the endpoint.
- Use the existing `IAuditWriter` abstraction so persisted audit behavior matches asset and assignment workflows.
- Use a new audit action/target pair for trip recalculation, with metadata limited to non-sensitive trip identifiers and current trip state.
- Return `404` for missing trips and trips outside the user's vehicle-group claims, matching current trip detail behavior.
- Do not add a migration unless implementation discovers a need; existing audit storage already supports this workflow.

## Task List

### Phase 1: Application Contract

- [ ] Task 1: Define recalculation DTO and service
- [ ] Task 2: Add audit constants and metadata shape
- [ ] Task 3: Add focused application tests

### Checkpoint: Application

- [ ] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj`
- [ ] Service returns current trip detail for authorized trips.
- [ ] Service returns not found for missing or unauthorized trips.
- [ ] Successful recalculation writes one audit record.

### Phase 2: API Wiring

- [ ] Task 4: Register the service and map `POST /api/trips/{tripId}/recalculate`
- [ ] Task 5: Add endpoint tests for auth, not found, success, and audit behavior

### Checkpoint: API

- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj`
- [ ] Unauthenticated requests are rejected.
- [ ] Unauthorized vehicle-group access returns `404`.
- [ ] Successful requests return the trip detail payload and write audit.

### Phase 3: Documentation and Verification

- [ ] Task 6: Update docs and project memory
- [ ] Task 7: Run release build and full release test suite

### Checkpoint: Complete

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice17\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice17\`
- [ ] `context.md`, `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `docs/user-manual.md` reflect the current behavior.

## Detailed Tasks

## Task 1: Define recalculation DTO and service

**Description:** Add `TripRecalculationService` and a response DTO in `Fleety.Application.Trips`. The service should call `TripHistoryService.GetAsync`, return the same not-found semantics for missing or unauthorized trips, and return the current trip detail on success.

**Acceptance criteria:**
- [ ] Service exposes `RecalculateAsync(Guid tripId, CancellationToken cancellationToken = default)`.
- [ ] Missing trips return `ApplicationError.NotFound`.
- [ ] Vehicle-group-restricted users cannot infer unauthorized trips.

**Verification:**
- [ ] Application tests cover success and not-found paths.

**Dependencies:** None

**Files likely touched:**
- `src/Fleety.Application/Trips/TripRecalculationService.cs`
- `src/Fleety.Application/Trips/TripRecalculationDtos.cs`
- `tests/Fleety.Application.Tests/Trips/TripRecalculationServiceTests.cs`

**Estimated scope:** Medium

## Task 2: Add audit constants and metadata shape

**Description:** Add audit action and target constants for trip recalculation and record metadata for successful recalculation requests.

**Acceptance criteria:**
- [ ] Successful recalculation calls `IAuditWriter.RecordAsync`.
- [ ] Audit target is the trip ID.
- [ ] Metadata includes vehicle ID, vehicle group ID, trip status, started timestamp, ended timestamp, and route point count.

**Verification:**
- [ ] Application test captures action, target type, target ID, and metadata.

**Dependencies:** Task 1

**Files likely touched:**
- `src/Fleety.Application/Auditing/AuditActions.cs`
- `src/Fleety.Application/Auditing/AuditTargetTypes.cs`
- `src/Fleety.Application/Trips/TripRecalculationService.cs`
- `tests/Fleety.Application.Tests/Trips/TripRecalculationServiceTests.cs`

**Estimated scope:** Small

## Task 3: Add focused application tests

**Description:** Cover service behavior without the web host so audit and authorization behavior are easy to reason about.

**Acceptance criteria:**
- [ ] Authorized recalculation returns the current trip detail.
- [ ] Missing trip returns not found and writes no audit record.
- [ ] Unauthorized vehicle-group access returns not found and writes no audit record.
- [ ] Successful recalculation writes exactly one audit record.

**Verification:**
- [ ] `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj`

**Dependencies:** Tasks 1-2

**Files likely touched:**
- `tests/Fleety.Application.Tests/Trips/TripRecalculationServiceTests.cs`

**Estimated scope:** Small

## Task 4: Register service and map endpoint

**Description:** Register `TripRecalculationService` in the web composition root and add a `POST` endpoint under the existing authenticated trip route group.

**Acceptance criteria:**
- [ ] `POST /api/trips/{tripId}/recalculate` is authenticated.
- [ ] Success returns `200 OK` with the recalculation response.
- [ ] Not found returns `404` using existing application error shape.

**Verification:**
- [ ] Endpoint tests compile and pass.

**Dependencies:** Tasks 1-3

**Files likely touched:**
- `src/Fleety.Web/Program.cs`
- `src/Fleety.Web/Api/TripsEndpoint.cs`

**Estimated scope:** Small

## Task 5: Add endpoint tests

**Description:** Extend trip API E2E tests with the new endpoint and replace services with in-memory repositories/audit writer where needed.

**Acceptance criteria:**
- [ ] Unauthenticated request is rejected.
- [ ] Authorized request returns current trip detail.
- [ ] Unauthorized vehicle-group request returns `404`.
- [ ] Successful request writes one audit record.

**Verification:**
- [ ] `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj`

**Dependencies:** Task 4

**Files likely touched:**
- `tests/Fleety.E2E.Tests/Api/TripsEndpointTests.cs`

**Estimated scope:** Medium

## Task 6: Update docs and project memory

**Description:** Record the implemented behavior and the deliberately deferred replay semantics.

**Acceptance criteria:**
- [ ] `context.md` states Slice 17 current behavior.
- [ ] `docs/architecture-context.md` lists the endpoint and audit behavior.
- [ ] `docs/next-iteration-context.md` advances the next implementation focus.
- [ ] `docs/user-manual.md` describes the endpoint and notes that it records a recalculation request without rewriting trips yet.
- [ ] `tasks/slice-17-todo.md` is checked off as implementation progresses.

**Verification:**
- [ ] Docs mention that trip replay/mutation remains deferred.

**Dependencies:** Tasks 1-5

**Files likely touched:**
- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-17-todo.md`

**Estimated scope:** Small

## Task 7: Run final verification

**Description:** Run the release build and full release test suite using a slice-specific artifact path.

**Acceptance criteria:**
- [ ] Release build succeeds with zero warnings.
- [ ] Full release test suite passes.
- [ ] Any skipped verification or blocked commit reason is documented in the final handoff.

**Verification:**
- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice17\`
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice17\`

**Dependencies:** Tasks 1-6

**Files likely touched:**
- None expected beyond docs if verification reveals issues.

**Estimated scope:** Small

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| The word "recalculate" may imply immediate trip mutation. | Medium | Document this slice as an auditable request foundation and keep response explicit. |
| Audit metadata could leak more than needed. | Low | Store only trip identifiers and current aggregate state, no raw route payload. |
| Endpoint could bypass vehicle-group authorization. | High | Reuse `TripHistoryService.GetAsync` and test restricted group access. |
| Future replay semantics may need a different response shape. | Medium | Keep response small and current-state oriented; avoid job IDs until queueing exists. |

## Open Questions

- Should the next slice make recalculation synchronous from stored telemetry or queue it as a background job?
- Should the UI expose recalculation only to administrators, or also dispatchers with vehicle-group access?
- Should future audit history have a read endpoint, or remain internal for now?

## Parallelization Opportunities

- Application tests and endpoint tests can be written in parallel after the service contract is defined.
- Documentation can be updated after endpoint behavior is stable.
- Replay/mutation design should remain sequential and separate from this slice.
