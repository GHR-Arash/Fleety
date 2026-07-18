# Slice 57 Plan: Alpha Release Readiness

## Objective

Prepare and tag the first internal alpha release after Phase 5 closure.

## Scope

- Confirm local PostgreSQL can start and migrations apply.
- Run standard automated verification.
- Run authenticated runtime smoke for dashboard, maintenance, reports, and representative report CSV exports.
- Document alpha release scope, limitations, verification, and rollback guidance.
- Tag `v0.1.0-alpha.1` only after verification passes.

## Out Of Scope

- Production deployment.
- GitHub release artifact publishing.
- Phase 6 health check implementation.
- Production security, observability, backup/restore, or performance hardening.

## Verification

```powershell
docker compose up -d postgres
.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj
dotnet build Fleety.slnx --no-restore
dotnet test Fleety.slnx --no-build
```

Runtime smoke:

- `POST /dev/bootstrap`
- `POST /dev/sign-in`
- `GET /dashboard`
- `GET /maintenance`
- `GET /reports`
- `GET /api/reports/vehicle-activity.csv?limit=5`
- `GET /api/reports/maintenance.csv?limit=5`
