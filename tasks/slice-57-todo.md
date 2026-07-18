# Slice 57 Todo: Alpha Release Readiness

- [x] Confirm PostgreSQL starts with Docker Compose.
- [x] Apply pending EF Core migrations.
- [x] Run final build.
- [x] Run final automated tests.
- [x] Run authenticated runtime smoke for dashboard, maintenance, reports, and report CSV routes.
- [x] Document alpha release scope, limitations, verification, and rollback guidance.
- [x] Commit and push release readiness docs.
- [x] Tag and push `v0.1.0-alpha.1`.

## Verification Results

- `docker compose up -d postgres` started `fleety-postgres`.
- `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj` built successfully and applied pending migrations.
- `dotnet build Fleety.slnx --no-restore` passed with 0 warnings.
- `dotnet test Fleety.slnx --no-build` passed 545/545 tests.
- Runtime smoke passed after development bootstrap/sign-in:
  - `/dashboard` returned 200.
  - `/maintenance` returned 200.
  - `/reports` returned 200.
  - `/api/reports/vehicle-activity.csv?limit=5` returned 200.
  - `/api/reports/maintenance.csv?limit=5` returned 200.

## Notes

- This slice tags an internal alpha, not a production release.
- `AGENTS.md` has an unrelated local modification and is excluded from this slice.
