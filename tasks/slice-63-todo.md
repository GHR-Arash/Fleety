# Slice 63 Todo: MVP-Load Live Map Probe Mode

- [x] Add configurable load options to `scripts/live-latency-probe.mjs`.
- [x] Seed multiple disposable vehicles/devices when load mode is requested.
- [x] Post telemetry bursts with bounded concurrency.
- [x] Collect browser live-update events until the expected count or timeout.
- [x] Emit JSON summary fields for event counts, missed updates, unique vehicles, and latency distribution.
- [x] Add an npm MVP-load command.
- [x] Update probe script tests.
- [x] Update docs and project context.
- [x] Run Slice 63 verification commands.

## Verification Results

- `npm run probe:live-latency:check` passed.
- First `dotnet build Fleety.slnx --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice63\` timed out, then failed because stale `VBCSCompiler` and `testhost.exe` processes held E2E build outputs.
- Stopped stale compiler/testhost processes; after a later stale testhost held `.artifacts\debug-bin-slice63\`, final verification used fresh `.artifacts\debug-bin-slice63b\` outputs.
- `dotnet build Fleety.slnx --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice63b\` passed with 0 warnings.
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter LiveLatencyProbeScriptTests --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice63b\` passed 2/2 tests.
- `dotnet test Fleety.slnx --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice63b\` passed 553/553 tests.
