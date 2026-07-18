# Slice 58 Todo: Health Checks And Operational Visibility

- [x] Add liveness endpoint.
- [x] Add readiness endpoint.
- [x] Add PostgreSQL readiness probe.
- [x] Add E2E/API tests for live, ready healthy, and ready unhealthy behavior.
- [x] Update Phase 6 and slice tracking docs.
- [x] Update user manual and project context docs.
- [x] Run focused health endpoint tests.
- [x] Run full build and test suite.
- [x] Run local runtime health smoke.
- [x] Commit and push Slice 58.

## Notes

- Health endpoints are anonymous by design so orchestrators and simple uptime probes can call them before authentication is available.
- Readiness currently checks PostgreSQL. Later Phase 6 work should add deeper operational signals for live clients, ingestion, processing failures, and background maintenance due generation.
- `AGENTS.md` has an unrelated local modification and is excluded from this slice.

## Verification Results

- `dotnet build Fleety.slnx --no-restore` passed with 0 warnings.
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter OperationalHealthEndpointTests --no-build` passed 3/3 tests.
- `dotnet test Fleety.slnx --no-build` passed 548/548 tests.
- Runtime smoke with local PostgreSQL and development app passed:
  - `GET /health/live` returned 200 JSON.
  - `GET /health/ready` returned 200 JSON.
