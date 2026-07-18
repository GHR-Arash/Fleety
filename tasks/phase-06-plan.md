# Phase 6 Plan: Hardening And Release Readiness

## Objective

Prepare Fleety for broader pilot use after the internal alpha by improving operability, performance evidence, security confidence, and release procedures.

## Scope

- Health checks and operational visibility.
- Telemetry-to-map latency measurement.
- MVP live-map load validation.
- Ingestion rate limiting.
- Processing failure visibility and retry path.
- Security and authorization review.
- Backup, restore, and retention runbooks.

## Vertical Slices

### Slice 58: Health Checks And Operational Visibility

**Goal:** Expose lightweight liveness/readiness endpoints for operators and deployment platforms.

**Acceptance criteria:**
- Anonymous `GET /health/live` reports web-process liveness.
- Anonymous `GET /health/ready` reports dependency readiness, starting with PostgreSQL connectivity.
- Readiness failures return `503` with machine-readable check details.
- Tests cover live, ready healthy, and ready unhealthy behavior.
- User and architecture docs describe the endpoints and current scope.

**Verification:**
- `dotnet build Fleety.slnx --no-restore`
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter OperationalHealthEndpointTests --no-build`
- `dotnet test Fleety.slnx --no-build`

## Deferred

- External metrics backend.
- Distributed tracing export.
- Alerting rules and runbooks.
- Production dashboards.
