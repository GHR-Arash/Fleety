# Slice 17 Todo: Trip Recalculation Foundation

## Phase 1: Application Contract

- [x] Define `TripRecalculationService`.
- [x] Define recalculation response DTO.
- [x] Reuse `TripHistoryService.GetAsync` for organization and vehicle-group authorization.
- [x] Add trip recalculation audit action and target constants.
- [x] Record successful recalculation requests through `IAuditWriter`.
- [x] Add application tests for success, missing trip, unauthorized group, and audit capture.
- [x] Run `dotnet test tests/Fleety.Application.Tests/Fleety.Application.Tests.csproj`.

## Phase 2: API Wiring

- [x] Register `TripRecalculationService`.
- [x] Add `POST /api/trips/{tripId}/recalculate`.
- [x] Return `200 OK` with current trip detail on success.
- [x] Return `404` for missing or unauthorized trips.
- [x] Add endpoint tests for unauthenticated, success, unauthorized group, and audit behavior.
- [x] Run `dotnet test tests/Fleety.E2E.Tests/Fleety.E2E.Tests.csproj`.

## Phase 3: Docs and Verification

- [x] Update `context.md`.
- [x] Update `docs/architecture-context.md`.
- [x] Update `docs/next-iteration-context.md`.
- [x] Update `docs/user-manual.md`.
- [x] Run release build with `.artifacts\release-bin-slice17\`.
- [x] Run full release tests with `.artifacts\release-bin-slice17\`.
- [x] Record any blocked commit or verification limitation in the final handoff.

## Deferred

- [ ] Rebuild trips from stored telemetry.
- [ ] Rewrite route points, distance, duration, or status.
- [ ] Add background job execution or progress tracking.
- [ ] Add UI controls for recalculation.
- [ ] Add audit history read APIs.
