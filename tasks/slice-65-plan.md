# Slice 65 Plan: Telemetry Ingestion Outcome Metrics

## Objective

Add process-local operational visibility for HTTP telemetry ingestion outcomes so operators can see accepted and rejected telemetry counts without querying logs or PostgreSQL.

## Scope

- Extend existing operational telemetry metrics with ingestion outcome counters.
- Record every HTTP telemetry endpoint outcome, including malformed payloads and service-level validation/authentication results.
- Expose an authenticated operations endpoint for the current snapshot.
- Add focused endpoint tests and update project documentation.

## Architecture Decisions

- Keep metrics process-local to match the existing latency metrics implementation.
- Keep the application operations contract independent of the ingestion project by storing outcome status as a string.
- Record counts at the web endpoint boundary because it sees malformed JSON and missing-body failures before the ingestion service is called.

## Verification

- `dotnet build Fleety.slnx --no-restore`
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter OperationalTelemetryMetricsEndpointTests`
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter HttpTelemetryIngestionEndpointTests`
- `dotnet test Fleety.slnx --no-build`

## Risks

- Process-local counters reset on restart; document that limitation clearly.
- In multi-instance deployments, this endpoint reports only the current web process until a shared metrics backend is added.
