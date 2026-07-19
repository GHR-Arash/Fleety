# Slice 62 Todo: Repo-Managed Playwright Probe Dependency

- [x] Add root Node package manifest with Playwright dependency.
- [x] Add npm scripts for probe check, browser install, and probe execution.
- [x] Ignore `node_modules/`.
- [x] Add package contract tests.
- [x] Update user manual and project context docs.
- [x] Run syntax check, build, and focused tests.

## Verification Results

- `npm install --package-lock-only --ignore-scripts` required network/cache approval and generated `package-lock.json`.
- `npm run probe:live-latency:check` passed.
- `dotnet build Fleety.slnx --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice62\` passed with 0 warnings.
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter LiveLatencyProbeScriptTests --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice62\` passed 2/2 tests.
- `dotnet test Fleety.slnx --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice62\` passed 553/553 tests.
