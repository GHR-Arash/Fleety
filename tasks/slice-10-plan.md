# Slice 10 Plan: Final Phase 1 Verification and Documentation

## Overview

Close Phase 1 by verifying the fleet visibility loop end to end, recording any environment blockers precisely, and updating project memory for Phase 2. This slice should not add new product features. It should prove the implemented registry, telemetry ingestion, latest state projection, live APIs, SignalR hub, MapLibre live map, and browser live update path are in a coherent state.

## Current Inputs

- Phase 1 Tasks 1-15 are implemented.
- Automated build and test verification passed through Slice 09 using `.artifacts\release-bin-slice09\`.
- Manual signed-in browser verification for the most recent UI slices has been blocked by the current Windows user's DPAPI key decrypt warnings.
- Local PostgreSQL uses Docker Compose and EF migrations.
- Development bootstrap/sign-in endpoints exist for local verification.

## In Scope

- Run canonical restore/build/test commands for the final Phase 1 state.
- Apply database migrations against local PostgreSQL if the environment allows it.
- Attempt a full local flow:
  - start PostgreSQL
  - start app
  - bootstrap/sign in
  - confirm registry pages and `/live`
  - post device telemetry
  - confirm live API/latest state
  - confirm browser live map/update behavior if signed-in browser verification works
- Verify organization and vehicle-group isolation through existing automated tests and targeted test evidence.
- Update docs and context to represent Phase 1 as complete or complete-with-manual-caveat.
- Prepare Phase 2 entry context for trips and historical activity.

## Out of Scope

- New Phase 2 implementation.
- New production auth/session management.
- Production tile provider selection.
- Fixing local Windows DPAPI profile/key corruption unless it blocks all verification and the user explicitly asks for environment repair.
- Refactoring completed Phase 1 code beyond small documentation or test-command corrections.

## Verification Strategy

1. Automated:
   - `dotnet restore Fleety.slnx`
   - `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-phase01-final\`
   - `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-phase01-final\`
2. Database:
   - `docker compose up -d postgres`
   - `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
3. Runtime:
   - Start the web app on an unused local port.
   - Verify unauthenticated protected routes redirect/reject.
   - If sign-in works, verify `/live` and a telemetry post reaches live state.
   - If sign-in remains blocked by DPAPI, record the exact blocker and rely on automated WebApplicationFactory/hub/API coverage.

## Phase 2 Handoff

Phase 2 should start with trip and historical activity design:

- Trip start/end detection from telemetry.
- Trip route point storage.
- Trip list filters by vehicle, driver, group, and date range.
- Trip detail route and summary metrics.
- Recalculation/audit behavior.
- CSV export path later in the phase.

## Risks and Mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Default output path still has stale locked testhost files | Medium | Use explicit final `BaseOutputPath` as done in prior slices. |
| NuGet restore intermittently hits network/source issues | Medium | Use existing `NuGet.Config`; if needed retry with `--ignore-failed-sources` and record the command used. |
| Local signed-in browser verification remains blocked by DPAPI | Medium | Preserve exact error evidence, confirm Kestrel/protected route behavior, and rely on automated server-render and hub/API tests. |
| Final docs over-accumulate history | Medium | Keep `context.md` current-state focused and move detailed history only where already present. |

## Completion Criteria

- Final Phase 1 restore/build/test result is recorded.
- Local migration/runtime verification is attempted and documented.
- Phase 1 checkpoint in `tasks/phase-01-todo.md` accurately reflects completed and blocked items.
- `context.md`, `docs/architecture-context.md`, `docs/next-iteration-context.md`, and `docs/user-manual.md` are compact and current.
- Phase 2 entry context is clear enough for the next planning slice.
