# Slice 60 Plan: Browser Live Latency Probe

## Objective

Add a browser-observable diagnostic path for live tracking updates so Phase 6 checks can measure beyond server-side SignalR publication.

## Scope

- Include server publication timestamp in `VehicleStateUpdated`.
- Record browser receipt/application timing in the `/live` SignalR browser module.
- Expose the latest browser-side diagnostic snapshot through `window.__fleetyLiveTrackingDiagnostics`.
- Dispatch a browser event after each live vehicle update is applied.
- Add focused tests for the SignalR payload and served browser probe hooks.
- Update current project docs.

## Out Of Scope

- Full 1,000-vehicle load harness.
- Persistent metrics storage.
- Production observability dashboard.
- Map tile provider timing.

## Verification

```powershell
dotnet build Fleety.slnx --no-restore
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter "LiveTrackingRealtimeTests|LiveTrackingBrowserProbeTests" --no-build
dotnet test Fleety.slnx --no-build
```
