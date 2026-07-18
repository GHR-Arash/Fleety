# Slice 58 Plan: Health Checks And Operational Visibility

## Objective

Add basic operational health endpoints so Fleety can be checked by humans, scripts, and deployment platforms before broader pilot work.

## On-Call Questions

1. Is the Fleety web process alive?
2. Can Fleety reach PostgreSQL before receiving traffic?
3. When readiness fails, which dependency failed?

## Scope

- Add anonymous `GET /health/live`.
- Add anonymous `GET /health/ready`.
- Check PostgreSQL readiness through EF Core database connectivity.
- Return bounded, machine-readable status fields.
- Add E2E/API tests for liveness, healthy readiness, and unhealthy readiness.
- Update docs and context.

## Out Of Scope

- Metrics export.
- Distributed tracing.
- Alerting rules.
- Production dashboards.
- Deep checks for SignalR client counts, background jobs, or queue depth.

## Verification

```powershell
dotnet build Fleety.slnx --no-restore
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter OperationalHealthEndpointTests --no-build
dotnet test Fleety.slnx --no-build
```
