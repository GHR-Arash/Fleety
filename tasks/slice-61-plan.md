# Slice 61 Plan: Runtime Browser Latency Probe Script

## Objective

Turn the Slice 60 browser diagnostics hook into a repeatable local runtime probe that can prove a real browser receives and applies a live telemetry update.

## Scope

- Add a Playwright-based Node script under `scripts/`.
- Use development bootstrap/sign-in against a running local Fleety app.
- Seed one disposable vehicle group, vehicle, tracking device, and device assignment through existing APIs.
- Open `/live`, wait for SignalR connection, post telemetry, and wait for `fleety:live-vehicle-state-updated`.
- Emit JSON containing server metrics, browser diagnostics, and the received browser event.
- Add lightweight automated coverage for script presence/contract.
- Update current docs and slice tracking.

## Out Of Scope

- Starting/stopping the web app or PostgreSQL from the script.
- 1,000-vehicle load generation.
- CI browser installation.
- Production credentials or non-development sign-in flows.

## Verification

```powershell
node --check scripts\live-latency-probe.mjs
dotnet build Fleety.slnx --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice61\
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter LiveLatencyProbeScriptTests --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice61\
dotnet test Fleety.slnx --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice61\
```
