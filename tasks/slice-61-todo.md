# Slice 61 Todo: Runtime Browser Latency Probe Script

- [x] Add Playwright live latency probe script.
- [x] Add script contract tests.
- [x] Update user manual and project context docs.
- [x] Run script syntax check.
- [x] Run focused tests.
- [x] Run build and full tests.

## Notes

- The script does not start PostgreSQL or the web app; it expects both to be running.
- The script requires shell Node to resolve `playwright` and have a Chromium browser available.
- This workspace's shell Node cannot currently resolve `playwright`, so runtime execution of the browser probe was not possible without adding/installing Node dependencies.

## Verification Results

- `node --check scripts\live-latency-probe.mjs` passed.
- `node scripts\live-latency-probe.mjs` executed and returned structured failure JSON because shell Node cannot resolve the `playwright` package in this workspace.
- `dotnet build Fleety.slnx --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice61\` passed with 0 warnings.
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter LiveLatencyProbeScriptTests --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice61\` passed 1/1 test.
- `dotnet test Fleety.slnx --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice61\` timed out before reporting results.
- Individual project test verification passed 552/552 total tests:
  - Domain 141/141
  - Application 134/134
  - Ingestion 5/5
  - Processing 48/48
  - Infrastructure 58/58
  - E2E 166/166
