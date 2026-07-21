# Slice 66 Plan: Telemetry Processing Failure Metrics

## Objective

Expose process-local visibility into unexpected telemetry processing failures after telemetry has been accepted for persistence.

## Scope

- Extend operational telemetry metrics with stage-specific processing failure samples.
- Record failures from post-persistence processing stages in HTTP telemetry ingestion.
- Return a controlled `500` problem response for unexpected processing exceptions while preserving validation/auth status behavior.
- Expose an authenticated `/api/operations/telemetry-processing` endpoint.
- Add focused tests and update current documentation.

## Architecture Decisions

- Keep the metrics process-local like existing latency and ingestion outcome metrics.
- Record failures inside `HttpTelemetryIngestionService`, where stage boundaries are explicit.
- Re-throw stage failures to the endpoint so the request still fails visibly instead of pretending telemetry was fully processed.
- Keep stage names as stable strings in the metrics payload for easy operator inspection.

## Verification

- `dotnet build Fleety.slnx --no-restore`
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter OperationalTelemetryMetricsEndpointTests --no-build`
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter HttpTelemetryIngestionEndpointTests --no-build`
- `dotnet test Fleety.slnx --no-build`
