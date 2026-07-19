# Slice 64 Todo: Capture MVP-Load Probe Evidence

- [x] Install locked Node probe dependencies.
- [x] Attempt Playwright managed Chromium install; blocked by CDN `403 AccessDenied` in this environment.
- [x] Add local browser executable path support for the probe.
- [x] Limit emitted browser event details by default so large probes stay readable.
- [x] Extend the MVP-load wait window to 300 seconds and make the full command summary-only.
- [x] Start PostgreSQL.
- [x] Apply database migrations.
- [x] Start the Development web app.
- [x] Run a small browser probe smoke.
- [x] Run the 1,000-vehicle MVP-load browser probe.
- [x] Record probe evidence and limitations.
- [x] Update context and milestone docs.
- [x] Commit Slice 64 evidence.

## Verification Results

- `npm ci` initially failed in the sandbox on npm registry/cache access; escalated rerun passed, adding 2 packages with 0 vulnerabilities.
- `npm run probe:live-latency:check` passed after Slice 64 script changes.
- `npm run playwright:install` failed in the sandbox on user cache write, then failed with escalation because the Playwright CDN returned `403 AccessDenied` for this location.
- Local Chrome was available at `C:\Program Files\Google\Chrome\Application\chrome.exe`; Slice 64 added `FLEETY_PROBE_BROWSER_EXECUTABLE_PATH` / `--browser-executable-path` support and used that executable for browser probes.
- `docker compose up -d postgres` confirmed `fleety-postgres` was running.
- `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj` passed; no migrations were applied because the database was already current.
- Development app health check returned `200` from `GET http://127.0.0.1:5128/health/live`.
- Smoke probe command:
  - `$env:FLEETY_PROBE_BROWSER_EXECUTABLE_PATH='C:\Program Files\Google\Chrome\Application\chrome.exe'; npm run probe:live-latency -- --vehicles=3 --samples-per-vehicle=1 --concurrency=2 --timeout-ms=60000`
  - Result: `status=passed`, `telemetryAcceptedCount=3`, `browserEventCount=3`, `uniqueUpdatedVehicleCount=3`, `missedBrowserUpdateCount=0`, diagnostics applied `3/3`.
  - Latency summary: receive-to-browser avg `871 ms`, p95/max `1206 ms`; publish-to-browser avg `17.67 ms`, p95/max `29 ms`; browser apply avg `55.83 ms`, p95/max `118.9 ms`.
- First MVP-load run exposed a harness issue: all `1000/1000` telemetry posts were accepted, browser diagnostics received `1000` and applied `998`, but the script reported `partial` because the previous `120000 ms` timer started before the 141-second telemetry burst finished.
- Corrected MVP-load command:
  - `$env:FLEETY_PROBE_BROWSER_EXECUTABLE_PATH='C:\Program Files\Google\Chrome\Application\chrome.exe'; npm run probe:live-latency:mvp-load`
  - Uses `--vehicles=1000 --samples-per-vehicle=1 --concurrency=25 --timeout-ms=300000 --output-event-limit=0`.
  - Result: `status=passed`, `telemetryAcceptedCount=1000`, `browserEventCount=1000`, `uniqueUpdatedVehicleCount=1000`, `missedBrowserUpdateCount=0`, diagnostics applied `1000/1000`, failed `0`.
  - Latency summary: receive-to-browser min `1277 ms`, avg `4452.16 ms`, p95 `5863 ms`, max `7467 ms`; publish-to-browser min `0 ms`, avg `7.73 ms`, p95 `34 ms`, max `217 ms`; browser apply min `1.5 ms`, avg `15.99 ms`, p95 `48.7 ms`, max `338.1 ms`.
  - Server metrics after the run included previous smoke/probe samples in the process-local aggregate: `publishedTelemetryCount=2003`, average receive-to-publish `3880.02 ms`, max receive-to-publish `7465.11 ms`.
- Stopped the local app process after probe capture; `GET /health/live` no longer connects and port `5128` is clear.
- `dotnet build Fleety.slnx --no-restore -p:BaseOutputPath=.artifacts\debug-bin-slice64\` passed with 0 warnings.
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter LiveLatencyProbeScriptTests --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice64\` passed 2/2 tests.
- `dotnet test Fleety.slnx --no-build -p:BaseOutputPath=.artifacts\debug-bin-slice64\` passed 553/553 tests.
