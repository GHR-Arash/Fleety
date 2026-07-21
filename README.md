# Fleety

Fleety is a modular .NET fleet management MVP for live vehicle tracking, telemetry ingestion, trips, geofences, alerts, reports, dashboard metrics, maintenance basics, and alpha-stage operational monitoring.

The current project state is a `v0.1.0-alpha.2` candidate after the compressed Phase 6 hardening pass.

## Prerequisites

- .NET 10 SDK
- Docker Desktop or another Docker Compose-compatible runtime
- Node.js 22 or later, only needed for the browser latency probe
- PowerShell, for the included local scripts

## Quick Start

Start PostgreSQL:

```powershell
docker compose up -d postgres
```

Restore .NET dependencies:

```powershell
dotnet restore Fleety.slnx
```

Apply database migrations:

```powershell
.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj
```

Run the web app:

```powershell
dotnet run --project src\Fleety.Web\Fleety.Web.csproj --urls http://127.0.0.1:5128
```

Open:

```text
http://127.0.0.1:5128
```

## Development Sign-In

Bootstrap local development data:

```http
POST http://127.0.0.1:5128/dev/bootstrap
```

Sign in at:

```text
http://127.0.0.1:5128/dev/sign-in
```

Default development account:

```text
admin@fleety.local
LocalDev123!
```

The `/dev/*` endpoints are Development-only helpers and are not production registration or account-management flows.

## Common Pages

- `/dashboard`: operational dashboard
- `/live`: live vehicle tracking map
- `/vehicles`: vehicle registry
- `/drivers`: driver registry
- `/devices`: tracking device registry
- `/assignments`: driver and device assignments
- `/trips`: trip history
- `/reports`: CSV report exports and preview
- `/geofences`: circle and polygon geofence management
- `/geofence-events`: geofence event history
- `/alert-rules`: alert rule management
- `/alerts`: alert workflow
- `/maintenance`: maintenance plans and records
- `/users`: organization user administration
- `/organization`: organization settings
- `/account`: current user account

## Verification

Build:

```powershell
dotnet build Fleety.slnx --no-restore
```

Run tests:

```powershell
dotnet test Fleety.slnx --no-build
```

Install Node dependencies for probes:

```powershell
npm ci
```

Check the live latency probe script:

```powershell
npm run probe:live-latency:check
```

Run dependency audit:

```powershell
npm audit --audit-level=high
```

## Operational Checks

Health endpoints do not require sign-in:

```http
GET /health/live
GET /health/ready
```

Authenticated operations endpoints:

```http
GET /api/operations/telemetry-latency
GET /api/operations/telemetry-ingestion
GET /api/operations/telemetry-processing
```

Telemetry ingestion endpoint:

```http
POST /api/ingestion/http/telemetry
Authorization: DeviceKey {device-secret}
Idempotency-Key: {stable-message-id}
Content-Type: application/json
```

Telemetry ingestion is rate limited. Over-limit requests return `429 Too Many Requests` with `Retry-After`.

## Browser Latency Probe

After PostgreSQL and the development app are running:

```powershell
npm run probe:live-latency
```

Run the 1,000-vehicle MVP-load sample:

```powershell
npm run probe:live-latency:mvp-load
```

If Playwright cannot download managed Chromium, use a local Chrome or Edge executable:

```powershell
$env:FLEETY_PROBE_BROWSER_EXECUTABLE_PATH='C:\Program Files\Google\Chrome\Application\chrome.exe'
npm run probe:live-latency
```

## Project Layout

- `src/Fleety.Domain`: core domain types and business rules
- `src/Fleety.Application`: use cases, DTOs, authorization contracts, and ports
- `src/Fleety.Infrastructure`: EF Core persistence and external adapters
- `src/Fleety.Ingestion`: telemetry ingestion and validation
- `src/Fleety.Processing`: latest state, trips, geofences, and alert processing
- `src/Fleety.Web`: Blazor UI, APIs, SignalR, auth, and app composition
- `tests/*`: unit, integration, and E2E test projects
- `docs/*`: product, architecture, operations, and user-facing docs
- `tasks/*`: slice plans, todos, and review artifacts

## Useful Docs

- `docs/user-manual.md`: practical user and local development manual
- `docs/devops-monitoring-guide.md`: monitoring and incident triage guide
- `docs/phase-6-summary.md`: non-developer Phase 6 summary
- `docs/architecture-context.md`: current architecture context
- `docs/next-iteration-context.md`: current iteration state and next work
- `docs/product-decisions.md`: accepted and deferred product decisions
- `docs/functional-requirements.md`: phase requirements
- `tasks/slice-67-security-review.md`: focused Phase 6 security review

## Current Alpha Limitations

Deferred beyond `v0.1.0-alpha.2`:

- durable automatic retry for failed telemetry processing
- distributed/shared metrics
- visual observability dashboard UI
- automated backup and restore jobs
- telemetry and audit retention workers
- stricter security headers and content security policy hardening
- external email, SMS, push, or webhook notification delivery
