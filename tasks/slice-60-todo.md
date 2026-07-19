# Slice 60 Todo: Browser Live Latency Probe

- [x] Add publication timestamp to live vehicle update payload.
- [x] Add browser diagnostics snapshot and event hook for live updates.
- [x] Add focused realtime and browser probe tests.
- [x] Update user manual and project context docs.
- [x] Run focused tests.
- [x] Run build and full tests.

## Notes

- Browser diagnostics are page-local and reset on reload.
- `publishToBrowserMilliseconds` depends on browser and server clocks being close enough for runtime probe use.
- The hook proves browser receipt and Blazor handoff; a later Playwright/runtime slice should seed telemetry and assert marker movement under load.

## Verification Results

- `dotnet build Fleety.slnx --no-restore` was blocked by a stale default-output `testhost` file lock.
- `dotnet build Fleety.slnx --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice60\` passed with 0 warnings.
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter "LiveTrackingRealtimeTests|LiveTrackingBrowserProbeTests" --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice60\` passed 12/12 tests.
- `dotnet test Fleety.slnx --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice60\` passed 551/551 tests.
