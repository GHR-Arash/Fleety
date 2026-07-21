# DevOps Monitoring Guide

## Purpose

This guide explains what a DevOps or operations team should monitor for Fleety during the internal alpha period.

It is written for people responsible for uptime, alerts, smoke checks, and incident response. It avoids application internals unless they are needed to operate the system.

## Current Alpha Monitoring Model

Fleety currently exposes simple health and operational endpoints.

Some metrics are process-local. That means they reset when the web app restarts and only describe the current app instance. This is acceptable for the alpha milestone, but production monitoring should eventually move these signals into a shared monitoring platform.

## Core Health Checks

### Liveness

Endpoint:

```http
GET /health/live
```

Expected healthy result:

- HTTP `200`

Use this to answer:

- Is the web process running?
- Can the app respond to HTTP requests?

Recommended alert:

- Alert if `/health/live` fails for 2-3 consecutive checks.

### Readiness

Endpoint:

```http
GET /health/ready
```

Expected healthy result:

- HTTP `200`

Expected unhealthy result:

- HTTP `503`

Readiness currently checks PostgreSQL connectivity.

Use this to answer:

- Can the app reach required dependencies?
- Should this instance receive traffic?

Recommended alert:

- Alert if `/health/ready` returns `503` for more than 1-2 minutes.

## Authenticated Operations Endpoints

The following endpoints require sign-in.

For automated monitoring, use a dedicated low-privilege monitoring account when production account policy exists. During local alpha checks, the Development admin account can be used only in Development environments.

### Telemetry Latency

Endpoint:

```http
GET /api/operations/telemetry-latency
```

What it shows:

- number of telemetry updates published to live tracking
- last received, processed, and published timestamps
- latest, average, and max receive-to-publish latency

Useful indicators:

- `publishedTelemetryCount` increasing while devices are active
- average receive-to-publish latency staying within expected limits
- max latency not growing continuously

Suggested watch points:

- Published count stops increasing while devices are known to be sending data.
- Average latency rises sharply.
- Max latency grows and never stabilizes.

### Telemetry Ingestion Outcomes

Endpoint:

```http
GET /api/operations/telemetry-ingestion
```

What it shows:

- total telemetry ingestion attempts seen by the current app process
- accepted count
- bad request count
- unauthorized count
- forbidden count
- duplicate/conflict count
- unprocessable count
- rate-limited count
- unexpected problem count
- last outcome

How to interpret common outcomes:

- `Accepted`: normal successful telemetry.
- `BadRequest`: malformed payload, missing required fields, or invalid JSON.
- `Unauthorized`: missing or invalid device secret.
- `Forbidden`: inactive or archived device.
- `Conflict`: duplicate idempotency key.
- `Unprocessable`: valid request shape, but telemetry cannot be used, such as no active device assignment.
- `RateLimited`: source is sending too many requests.
- `Problem`: unexpected server-side failure.

Recommended alerts:

- Alert on any sustained increase in `Problem`.
- Alert when `Unauthorized` spikes, because it may indicate wrong device secrets or abuse.
- Alert when `RateLimited` increases rapidly, because a device or integration may be malfunctioning.
- Alert when `Accepted` drops unexpectedly during active operating hours.

### Telemetry Processing Failures

Endpoint:

```http
GET /api/operations/telemetry-processing
```

What it shows:

- total post-ingestion processing failures
- counts by processing stage
- last failed stage
- last exception type and message

Stages may include:

- `LatestVehicleState`
- `DriverAssignmentLookup`
- `TripProcessing`
- `OverspeedAlertCreation`
- `IdleAlertCreation`
- `GeofenceProcessing`
- `GeofenceAlertCreation`
- `GeofenceEventPublishing`
- `LiveTrackingPublishing`

Recommended alerts:

- Alert on any increase in total processing failures.
- Escalate immediately if failures affect `LatestVehicleState` or `LiveTrackingPublishing`, because dispatchers may stop seeing fresh live state.
- Escalate if `TripProcessing` or `GeofenceProcessing` failures persist, because historical activity or events may become incomplete.

## Telemetry Ingestion Rate Limiting

Fleety rate limits HTTP telemetry ingestion.

Endpoint affected:

```http
POST /api/ingestion/http/telemetry
```

Over-limit response:

- HTTP `429 Too Many Requests`
- `Retry-After` response header

Operational meaning:

- A device or integration is sending too many telemetry requests in a short window.
- The current alpha limiter is process-local.
- The limiter partitions by hashed device authorization header when present, otherwise by remote IP.

Recommended response:

- Check whether one device or integration is sending repeated telemetry too quickly.
- Confirm device firmware or integration retry behavior respects `Retry-After`.
- If many devices are affected at once, review app instance count and expected telemetry interval assumptions.

## Live Tracking Browser Probe

Fleety includes a Playwright-based local probe for live tracking latency.

Syntax check:

```powershell
npm run probe:live-latency:check
```

Single/update probe:

```powershell
npm run probe:live-latency
```

MVP-load sample:

```powershell
npm run probe:live-latency:mvp-load
```

The probe expects:

- PostgreSQL running
- Development web app running
- Playwright browser available, or a local Chrome/Edge path supplied with `FLEETY_PROBE_BROWSER_EXECUTABLE_PATH`

Use this probe before release candidates or after live tracking changes.

## Local Smoke Checklist

Use this checklist after deployments or major configuration changes.

1. Check liveness:

```powershell
curl http://127.0.0.1:5128/health/live
```

2. Check readiness:

```powershell
curl http://127.0.0.1:5128/health/ready
```

3. Confirm database migrations are applied:

```powershell
.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj
```

4. Run automated verification:

```powershell
dotnet build Fleety.slnx --no-restore
dotnet test Fleety.slnx --no-build
```

5. Run live probe syntax check:

```powershell
npm run probe:live-latency:check
```

6. Run dependency audit before alpha release packaging:

```powershell
npm audit --audit-level=high
```

## Incident Triage

### App Is Down

Symptoms:

- `/health/live` fails.

Check:

- web process status
- app logs
- port binding
- recent deployment changes

### App Is Running But Not Ready

Symptoms:

- `/health/live` returns `200`
- `/health/ready` returns `503`

Check:

- PostgreSQL container/service status
- connection string
- database network reachability
- migration state

### Devices Cannot Send Telemetry

Symptoms:

- `Unauthorized`, `Forbidden`, `Unprocessable`, or `RateLimited` counts increase.

Check:

- device secret validity
- device active status
- active device-to-vehicle assignment
- telemetry payload shape
- duplicate idempotency keys
- device retry interval

### Dispatchers Do Not See Live Updates

Symptoms:

- accepted telemetry continues
- live map does not update
- `LiveTrackingPublishing` failures increase
- latency metrics stop updating

Check:

- SignalR hub connectivity
- browser console during an interactive check
- operations latency endpoint
- processing failure endpoint
- recent app logs

### Reports Or History Look Incomplete

Symptoms:

- live tracking works, but trips, geofences, alerts, or reports appear incomplete.

Check:

- `TripProcessing` failures
- `GeofenceProcessing` failures
- alert creation failures
- database migrations
- relevant CSV/export endpoint authorization and filters

## Alpha Limitations

The following are known limitations for `v0.1.0-alpha.2`:

- Metrics are process-local and reset on restart.
- Metrics are not yet pushed to Prometheus, Grafana, Application Insights, or another central platform.
- There is no visual observability dashboard UI yet.
- Failed telemetry processing is visible, but not automatically retried from a durable queue.
- Backup/restore automation and retention workers are not implemented yet.
- Security-header and content security policy hardening are deferred.

## Recommended Production Monitoring Later

Before broader production use, add:

- centralized metrics storage
- dashboard panels for health, ingestion, processing, live clients, database, and alerts
- durable failed-processing queue with retry and dead-letter handling
- log aggregation with searchable correlation IDs
- backup and restore jobs with tested restore drills
- telemetry and audit retention enforcement
- uptime checks from outside the hosting network
