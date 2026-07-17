# Slice 47 Plan: Dashboard Summary Foundation

## Goal

Add a trusted authenticated dashboard summary API for fleet status, trips, alerts, distance, idle time, utilization, driver activity, and maintenance placeholders.

## Scope

- Add dashboard DTOs and repository contract in `Fleety.Application`.
- Add `DashboardSummaryService` to apply organization and vehicle-group authorization.
- Add EF-backed dashboard summary repository in `Fleety.Infrastructure`.
- Add authenticated `GET /api/dashboard/summary`.
- Cover service authorization, repository metrics, and endpoint wiring with tests.

## Acceptance Criteria

- Dashboard summary is organization-scoped.
- Vehicle-group restricted users only see authorized groups.
- Requested unauthorized vehicle groups return `404`.
- Metrics include drill-through links to existing source pages.
- Tests pass for application, infrastructure, and E2E coverage.

## Verification

```powershell
dotnet build src\Fleety.Web\Fleety.Web.csproj --no-restore
dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --no-restore --filter DashboardSummaryServiceTests
dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --no-restore --filter DashboardSummaryRepositoryTests
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --no-restore --filter DashboardEndpointTests
```
