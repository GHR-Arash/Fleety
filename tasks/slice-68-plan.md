# Slice 68 Plan: Simple Telemetry Ingestion Rate Limiting

## Objective

Add a simple process-local rate limit to the HTTP telemetry ingestion endpoint so abusive or malfunctioning devices receive `429 Too Many Requests`.

## Scope

- Add configurable process-local fixed-window rate limiting for `/api/ingestion/http/telemetry`.
- Partition by hashed `Authorization` header when present, falling back to remote IP.
- Return `429` with `Retry-After` when the partition is over limit.
- Add focused endpoint tests.
- Document the process-local alpha limitation.

## Verification

- `dotnet build Fleety.slnx --no-restore`
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter HttpTelemetryIngestionEndpointTests --no-build`
- `dotnet test Fleety.slnx --no-build`
