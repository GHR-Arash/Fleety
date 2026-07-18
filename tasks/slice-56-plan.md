# Slice 56 Plan: Phase 5 Verification And Docs

## Objective

Close Phase 5 by verifying dashboard, report, and maintenance behavior, recording the final project state, and moving the next implementation focus to Phase 6 hardening and release readiness.

## Scope

- Review Phase 5 task and context documents for stale maintenance/report/dashboard notes.
- Confirm `docs/user-manual.md`, `context.md`, `docs/architecture-context.md`, and `docs/next-iteration-context.md` describe the completed Phase 5 surface.
- Run final build and test verification.
- Smoke-check protected `/dashboard`, `/maintenance`, `/reports`, and representative report CSV routes against the local development app when the local database is available.
- Mark Phase 5 exit criteria complete when verification passes.

## Out Of Scope

- New dashboard, report, or maintenance product behavior.
- Phase 6 hardening implementation.
- Production deployment or cloud infrastructure setup.

## Verification

```powershell
dotnet build Fleety.slnx --no-restore
dotnet test Fleety.slnx --no-build
docker compose up -d postgres
.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj
dotnet run --project src\Fleety.Web\Fleety.Web.csproj --no-launch-profile --urls http://127.0.0.1:5128
```

Runtime smoke targets:

- `POST /dev/bootstrap`
- `GET /dev/sign-in`
- `GET /dashboard`
- `GET /maintenance`
- `GET /reports`
- `GET /api/reports/vehicle-activity.csv?limit=5`
- `GET /api/reports/maintenance.csv?limit=5`
