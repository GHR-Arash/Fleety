# Slice 62 Plan: Repo-Managed Playwright Probe Dependency

## Objective

Make the live latency browser probe runnable from the repository with a documented Node package entry point instead of requiring ad hoc Playwright installation knowledge.

## Scope

- Add a root `package.json` with Playwright as a development dependency.
- Add npm scripts for syntax checking, browser install, and running the live latency probe.
- Ignore `node_modules/`.
- Add focused test coverage for the probe package contract.
- Update project docs and slice tracking.

## Out Of Scope

- Installing Node packages in this environment.
- Committing a lockfile generated from the package registry.
- Starting PostgreSQL or the web app from npm scripts.
- CI pipeline changes.

## Verification

```powershell
node --check scripts\live-latency-probe.mjs
dotnet build Fleety.slnx --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice62\
dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter LiveLatencyProbeScriptTests --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice62\
```
