# Alpha Release Readiness

## Candidate

- Version: `v0.1.0-alpha.1`
- Intended audience: internal testing and controlled pilot evaluation.
- Release type: alpha, not production-ready.
- Source branch: `main`

## Release Scope

This alpha includes the completed MVP foundation through Phase 5:

- Organization-scoped user, role, permission, password, and organization settings workflows.
- Fleet registry for vehicle groups, vehicles, drivers, tracking devices, and assignments.
- HTTP telemetry ingestion, latest vehicle state, live tracking UI/API, MapLibre map, and SignalR updates.
- Trip detection/history, trip route views, trip recalculation, and CSV exports.
- Circle/polygon geofence management, event history, CSV exports, and realtime live-map event feed.
- Alert rules for geofence, overspeed, idle, and offline events, plus alert list, acknowledgement, resolution, assignment, notes, escalation, and in-app notifications.
- Dashboard, operational reports, organization-timezone report behavior, maintenance plans, maintenance records, due generation, and maintenance availability indicators.

## Verification

- `docker compose up -d postgres` started `fleety-postgres`.
- `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj` built successfully and applied pending migrations.
- `dotnet build Fleety.slnx --no-restore` passed with 0 warnings.
- `dotnet test Fleety.slnx --no-build` passed 545/545 tests.
- Runtime smoke passed after `POST /dev/bootstrap` and `POST /dev/sign-in`:
  - `GET /dashboard` returned 200.
  - `GET /maintenance` returned 200.
  - `GET /reports` returned 200.
  - `GET /api/reports/vehicle-activity.csv?limit=5` returned 200.
  - `GET /api/reports/maintenance.csv?limit=5` returned 200.

## Known Alpha Limitations

- No production hosting provider is selected.
- No production observability dashboard is implemented yet; health endpoints, process-local telemetry latency metrics, browser live update probe hooks, and a repo-managed local Playwright latency/load probe exist.
- No production backup/restore runbook exists yet.
- Local MVP-load validation has passed for 1,000 accepted telemetry posts and 1,000 browser-applied live updates with zero missed updates. This is Development-local evidence, not production load-test evidence.
- No final security review has been completed for authentication, device credentials, authorization, and exports.
- Email/SMS/webhook notification delivery, automatic escalation policies, active alert schedules, advanced geofence editing, and scheduled report delivery remain deferred.
- Development sign-in/bootstrap endpoints are for local development only and must not be exposed in production.

## Rollback

For an internal alpha tag, rollback means returning consumers to the previous pushed commit or deleting/replacing the alpha deployment artifact.

Recommended rollback steps:

1. Stop the alpha deployment or local app process.
2. Check out the previous known-good commit before the alpha tag.
3. Reapply migrations only if the target database state is compatible.
4. Verify `dotnet build Fleety.slnx --no-restore`, `dotnet test Fleety.slnx --no-build`, and local sign-in smoke.

## Post-Release Next Steps

1. Create GitHub release notes from this readiness document if a GitHub Release entry is needed.
2. Extend Phase 6 operational visibility beyond health checks, process-local telemetry latency metrics, and browser probe hooks.
3. Complete security and authorization review before any broader pilot.
