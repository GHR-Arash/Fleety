# Slice 63 Plan: MVP-Load Live Map Probe Mode

## Objective

Extend the repo-managed live latency probe so it can validate `/live` behavior with a configurable number of visible vehicles and telemetry samples.

## Scope

- Keep the single-vehicle latency probe as the default.
- Add CLI/environment options for vehicle count, samples per vehicle, and telemetry post concurrency.
- Collect all browser-applied live update events during the run.
- Emit compact JSON summary values for received events, missed updates, unique updated vehicles, and latency min/average/p95/max.
- Add an npm command for the 1,000-vehicle MVP-load sample.
- Update script tests, user docs, and current project context.

## Verification

- `npm run probe:live-latency:check`
- `dotnet build Fleety.slnx --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice63\`
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter LiveLatencyProbeScriptTests --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice63\`
- `dotnet test Fleety.slnx --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice63\`
