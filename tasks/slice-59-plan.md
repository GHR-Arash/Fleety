# Slice 59 Plan: Telemetry Latency Metrics

## Objective

Expose a small operational signal for accepted telemetry reaching live tracking publication so Phase 6 load and smoke scripts can measure telemetry-to-map server latency.

## Scope

- Add an in-memory telemetry latency metrics contract and implementation.
- Record latest-state `ReceivedAt` to SignalR publication latency after `VehicleStateUpdated` fanout succeeds.
- Expose an authenticated `GET /api/operations/telemetry-latency` endpoint.
- Add focused endpoint and publisher tests.
- Update docs and project context.

## Out Of Scope

- Persistent metrics storage.
- Prometheus/OpenTelemetry export.
- Browser-side marker-render timing.
- Load-test harness implementation.

## Verification

```powershell
dotnet build Fleety.slnx --no-restore
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter "OperationalTelemetryMetricsEndpointTests|LiveTrackingRealtimeTests" --no-build
dotnet test Fleety.slnx --no-build
```
