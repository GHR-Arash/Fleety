# Fleety User Manual

## Current Scope

Fleety currently supports local development sign-in and basic fleet registry APIs for:

- Vehicle groups
- Vehicles
- Drivers
- Tracking devices
- Driver and device assignments
- HTTP telemetry ingestion
- Live tracking UI, APIs, MapLibre map, and SignalR updates
- Trip history UI and APIs
- Trip CSV export
- Trip recalculation endpoint
- Reports UI
- Dashboard UI and summary API
- Maintenance plan APIs
- Maintenance record APIs
- Maintenance UI
- Maintenance availability indicators in vehicle and live tracking views
- Operational liveness and readiness endpoints
- Vehicle activity CSV export
- Idle vehicle, offline vehicle, driver activity, and maintenance CSV exports
- Geofence management UI and APIs
- Debounced geofence event history UI, APIs, and CSV export
- Realtime geofence event notifications on the live tracking page
- Geofence, overspeed, idle, and offline alert rule management UI/APIs, duplicate suppression, list, in-app notifications, assignment, notes, escalation, acknowledgement, and resolution workflow
- Organization user, role, permission, organization settings, and password management
- Telemetry-to-live-tracking latency metrics endpoint
- Telemetry ingestion outcome metrics endpoint
- Telemetry processing failure metrics endpoint

For a plain-language overview of geofencing behavior, workflows, alerts, and current limitations, see `docs/geofencing-guide.md`.

For a plain-language overview of trips, trip calculation, route points, reports, and recalculation, see `docs/trips-guide.md`.

For a plain-language overview of idle and offline alerts, see `docs/idle-offline-alerts-guide.md`.

Administrative create, update, archive, status, secret-rotation, assign, end-assignment, and trip recalculation actions are audit logged internally. There is no user-facing audit log page yet.

Focused Phase 6 security review notes live in `tasks/slice-67-security-review.md`.

For a non-developer summary of the Phase 6 hardening pass, see `docs/phase-6-summary.md`.

For DevOps monitoring and incident triage guidance, see `docs/devops-monitoring-guide.md`.

The compressed Phase 6 alpha-readiness pass is complete for `v0.1.0-alpha.2` candidacy. Deeper distributed observability, durable processing retry, backup/restore automation, retention workers, and security-header/CSP hardening remain deferred beyond alpha.2.

## Local Setup

Start PostgreSQL:

```powershell
docker compose up -d postgres
```

Apply database migrations:

```powershell
.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj
```

Run the web app:

```powershell
dotnet run --project src\Fleety.Web\Fleety.Web.csproj --urls http://127.0.0.1:5128
```

## Operational Health

Health endpoints do not require sign-in:

- `GET /health/live`: returns `200` when the web process can respond.
- `GET /health/ready`: returns `200` when required dependencies are ready, or `503` with check details when a required dependency fails.

Readiness currently checks PostgreSQL connectivity.

## Operational Telemetry Metrics

The telemetry latency endpoint requires sign-in:

- `GET /api/operations/telemetry-latency`: returns the in-memory count of telemetry updates published to live tracking, last received/processed/published timestamps, and latest/average/max receive-to-publish latency in milliseconds.
- `GET /api/operations/telemetry-ingestion`: returns process-local HTTP telemetry ingestion outcome counts, including accepted, bad request, unauthorized, forbidden, conflict, unprocessable, problem, and last-outcome details.
- `GET /api/operations/telemetry-processing`: returns process-local post-persistence telemetry processing failure counts by stage plus last failure details.

Metrics reset when the web process restarts. The current latency signal measures server-side accepted telemetry receipt through SignalR `VehicleStateUpdated` publication; it does not measure browser rendering or map tile loading time.

The `/live` browser SignalR module also exposes a browser-side diagnostic hook for scripted probes:

- `window.__fleetyLiveTrackingDiagnostics.snapshot`: current connection state plus recent live vehicle update timings.
- `fleety:live-vehicle-state-updated`: browser event dispatched after a `VehicleStateUpdated` message is handed to the Blazor page.

The browser diagnostic snapshot includes telemetry received time, server processed time, server published time, browser received time, browser applied time, publish-to-browser milliseconds, and browser apply milliseconds for recent updates. These values are browser-process local and reset when the page reloads.

Install the Node probe dependencies once:

```powershell
npm ci
npm run playwright:install
```

Run the local browser latency probe after PostgreSQL and the development web app are already running:

```powershell
npm run probe:live-latency
```

Use `npm run probe:live-latency:check` for a syntax-only check. The probe uses Development-only `/dev/bootstrap` and `/dev/sign-in`, creates disposable probe fleet assets through the authenticated APIs, opens `/live`, posts telemetry, waits for `fleety:live-vehicle-state-updated`, and prints JSON with browser and server latency measurements.

Run the MVP-load sample after the development app is running:

```powershell
npm run probe:live-latency:mvp-load
```

The MVP-load command seeds 1,000 disposable vehicles, posts one telemetry sample per vehicle with bounded concurrency, waits up to 300 seconds for browser updates, and reports browser event count, unique updated vehicles, missed updates, and latency min/average/p95/max values. The default probe still runs one vehicle and one telemetry sample. The same settings can be supplied as CLI options, such as `--vehicles=25`, `--samples-per-vehicle=2`, `--concurrency=10`, and `--timeout-ms=60000`.

Optional environment variables:

- `FLEETY_BASE_URL`: defaults to `http://127.0.0.1:5128`
- `FLEETY_DEV_ADMIN_EMAIL`: defaults to `admin@fleety.local`
- `FLEETY_DEV_ADMIN_PASSWORD`: defaults to `LocalDev123!`
- `FLEETY_PROBE_HEADLESS`: set to `false` to show Chromium
- `FLEETY_PROBE_TIMEOUT_MS`: defaults to `30000`
- `FLEETY_PROBE_VEHICLE_COUNT`: defaults to `1`
- `FLEETY_PROBE_SAMPLES_PER_VEHICLE`: defaults to `1`
- `FLEETY_PROBE_CONCURRENCY`: defaults to `10`
- `FLEETY_PROBE_OUTPUT_EVENT_LIMIT`: defaults to `10`; set to `0` for summary-only output
- `FLEETY_PROBE_BROWSER_EXECUTABLE_PATH`: optional path to a local Chrome/Edge executable when `npm run playwright:install` cannot download managed Chromium

## Development Sign-In

Bootstrap local data:

```http
POST /dev/bootstrap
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

## Account And Organization

Use `/account` to review your profile, roles, vehicle-group access, and change your own password.

Organization administrators can use `/users` to create users, assign roles, activate/deactivate users, reset temporary passwords, and restrict non-admin users to selected vehicle groups.

Organization administrators can use `/organization` to edit the organization name and default timezone.

User management endpoints:

- `GET /api/users`
- `POST /api/users`
- `GET /api/users/{userId}`
- `PATCH /api/users/{userId}`
- `PATCH /api/users/{userId}/status`
- `PATCH /api/users/{userId}/roles`
- `PATCH /api/users/{userId}/vehicle-groups`
- `POST /api/users/{userId}/reset-password`
- `GET /api/roles`
- `POST /api/account/change-password`
- `GET /api/organization`
- `PATCH /api/organization`

## Vehicle Groups

Use `/vehicle-groups` in the browser to create and list vehicle groups.

API endpoints:

- `GET /api/vehicle-groups`
- `POST /api/vehicle-groups`
- `PUT /api/vehicle-groups/{vehicleGroupId}`

## Vehicles

Use `/vehicles` in the browser to list, create, edit, and archive vehicles.

API endpoints:

- `GET /api/vehicles`
- `GET /api/vehicles/{vehicleId}`
- `POST /api/vehicles`
- `PUT /api/vehicles/{vehicleId}`
- `DELETE /api/vehicles/{vehicleId}`

Archived vehicles are excluded from the active vehicle list.

## Drivers

Use `/drivers` in the browser to list, create, edit, suspend/reactivate, and archive drivers.

API endpoints:

- `GET /api/drivers`
- `GET /api/drivers/{driverId}`
- `POST /api/drivers`
- `PUT /api/drivers/{driverId}`
- `PUT /api/drivers/{driverId}/status`
- `DELETE /api/drivers/{driverId}`

Suspended drivers remain visible. Archived drivers are excluded from the active driver list.

## Tracking Devices

Use `/devices` in the browser to list devices, create devices, activate/deactivate devices, and rotate secrets.

API endpoints:

- `GET /api/devices`
- `GET /api/devices/{deviceId}`
- `POST /api/devices`
- `PUT /api/devices/{deviceId}/status`
- `POST /api/devices/{deviceId}/rotate-secret`

Create and rotate-secret responses return the plaintext device secret once. Normal device responses do not include plaintext secrets or secret hashes.

Inactive devices remain visible. Archived devices are excluded from the active device list.

## Assignments

Use `/assignments` in the browser to assign/end driver assignments and device assignments.

Driver assignment endpoints:

- `POST /api/driver-assignments`
- `PATCH /api/driver-assignments/{assignmentId}/end`
- `GET /api/drivers/{driverId}/assignments`

Device assignment endpoints:

- `POST /api/vehicles/{vehicleId}/device-assignment`
- `DELETE /api/vehicles/{vehicleId}/device-assignment`
- `GET /api/vehicles/{vehicleId}/device-assignments`

Assignments preserve history. A vehicle can have one active driver assignment and one active device assignment. Reassignment requires ending the active assignment first.

## HTTP Telemetry

Devices submit telemetry to:

```http
POST /api/ingestion/http/telemetry
Authorization: DeviceKey {device-secret}
Idempotency-Key: {stable-message-id}
Content-Type: application/json
```

Payload:

```json
{
  "deviceId": "tracker-001",
  "timestamp": "2026-07-12T13:45:00Z",
  "latitude": 35.6892,
  "longitude": 51.3890,
  "speedKph": 42.5,
  "headingDegrees": 87.0,
  "altitudeMeters": 1180.0,
  "accuracyMeters": 8.0,
  "ignitionOn": true,
  "odometerMeters": 12543000,
  "engineHoursSeconds": 361200,
  "batteryPercent": 82
}
```

Accepted telemetry returns `202`. Missing or invalid device credentials return `401`, inactive devices return `403`, duplicate idempotency keys return `409`, and unusable telemetry such as impossible coordinates or missing active assignment returns `422`.

Telemetry ingestion is rate limited with a process-local fixed window. Over-limit requests return `429 Too Many Requests` with a `Retry-After` response header. The current alpha limiter partitions by hashed device authorization header when present and otherwise by remote IP address.

Accepted telemetry also updates the internal latest vehicle state projection used by the live tracking APIs.

Accepted telemetry also updates internal trip history. Moving telemetry can start a trip, valid coordinates append route points, and stopped telemetry can complete the active trip.

Accepted telemetry also updates internal geofence state for active circle and polygon geofences assigned to the vehicle's group. The first observation establishes whether the vehicle is inside or outside. Later transitions must remain in the changed state for the configured debounce window before internal entered/exited event records are created.

## Trip History APIs

Trip history endpoints require a signed-in user:

- `GET /api/trips`
- `GET /api/trips/{tripId}`
- `GET /api/trips/{tripId}/route`
- `GET /api/trips/export.csv`
- `POST /api/trips/{tripId}/recalculate`

`GET /api/trips` supports optional `vehicleId`, `driverId`, `vehicleGroupId`, `status`, `from`, `to`, and `limit` query parameters. Results include vehicle and optional driver summaries, trip status, start/end timestamps, duration, distance, and route point count.

The route endpoint returns ordered stored route points with timestamp, coordinates, speed, heading, and source telemetry ID.

`GET /api/trips/export.csv` supports the same filters and returns a CSV attachment for the authorized trip rows. CSV timestamps are ISO-8601 UTC/offset values.

`POST /api/trips/{tripId}/recalculate` records an audited recalculation request, replays stored telemetry inside the current trip time window, rebuilds the existing trip route points and derived distance/timing fields, and returns the updated authorized trip detail. It does not split, merge, or create trips.

Vehicle activity report endpoint:

- `GET /api/reports/vehicle-activity.csv`
- `GET /api/reports/idle-vehicles.csv`
- `GET /api/reports/offline-vehicles.csv`
- `GET /api/reports/driver-activity.csv`
- `GET /api/reports/maintenance.csv`

The vehicle activity export supports optional `vehicleGroupId`, `from`, `to`, `fromDate`, `toDate`, and `limit` query parameters. It returns authorized active vehicles with active driver, latest status, latest telemetry timestamps, trip counts, distance, duration, and route point totals.

Idle, offline, and driver activity exports support the same `vehicleGroupId`, `from`, `to`, `fromDate`, `toDate`, and `limit` parameters. Idle and offline exports filter vehicle activity rows by latest status. Driver activity exports include rows with an active assigned driver.

Maintenance CSV export supports optional `vehicleGroupId`, `status`, `from`, `to`, `fromDate`, `toDate`, and `limit` query parameters and returns authorized maintenance records.

`fromDate` and `toDate` are date-only filters in the organization's default timezone. Existing `from` and `to` timestamp filters remain supported and take precedence when supplied. Report CSV timestamps are formatted in the organization default timezone.

Trip counts and route point totals include trips that overlap the selected period. `DurationSeconds` is clipped to the selected period. `DistanceMeters` uses stored route points to count route segments inside the selected period when possible. If the selected period has too few route points for a trip, the report falls back to that trip's stored full distance.

## Reports UI

Use `/reports` in the browser to preview and export operational reports.

The page currently provides:

- Vehicle group and date filters
- Summary cards for vehicles shown, active trips, completed trips, distance, and duration
- Vehicle activity preview table
- Vehicle activity CSV export
- Idle vehicles CSV export
- Offline vehicles CSV export
- Driver activity CSV export
- Maintenance CSV export

The summary cards are calculated from the currently loaded preview rows and selected filters.

## Dashboard API

Use `/dashboard` in the browser to review the current operational summary.

The page shows:

- Vehicle group and date filters
- Metric cards for vehicles, active trips, open alerts, distance, idle time, utilization, active drivers, and maintenance due
- Fleet status counts
- Trip, alert, and maintenance summary panels
- Drill-through links to source pages such as live tracking, trips, alerts, reports, and maintenance placeholders

Dashboard summary endpoint:

- `GET /api/dashboard/summary`

Optional filters:

- `vehicleGroupId`
- `from`
- `to`
- `fromDate`
- `toDate`

`fromDate` and `toDate` are date-only filters in the organization's default timezone. Existing `from` and `to` timestamp filters remain supported and take precedence when supplied. The response includes fleet metrics, status counts, trip summary, alert summary, maintenance due count, unavailable maintenance vehicle count, and links back to source pages. Results are limited to the signed-in user's organization and allowed vehicle groups.

## Maintenance Plans

Maintenance plan endpoints require a signed-in user:

- `GET /api/maintenance-plans`
- `POST /api/maintenance-plans`
- `GET /api/maintenance-plans/{maintenancePlanId}`
- `PATCH /api/maintenance-plans/{maintenancePlanId}`
- `PATCH /api/maintenance-plans/{maintenancePlanId}/status`

Maintenance plans are assigned to vehicle groups and can define calendar, odometer, and engine-hour intervals. At least one interval is required. Status changes support active, inactive, and archived plans.

Use `maintenance-plans.http` for local request examples.

## Maintenance Records

Use `/maintenance` in the browser to manage maintenance plans and service records.

The page supports:

- Vehicle group and record status filters
- Plan create, edit, activate, deactivate, and archive controls
- Record scheduling for active vehicles and active plans
- Scheduled-record complete and cancel actions
- Summary counts for plans, scheduled records, completed records, and due records
- Plan intervals, next-due markers, assigned groups, record readings, cost, notes, and status display

Maintenance record endpoints require a signed-in user:

- `GET /api/maintenance-records`
- `POST /api/maintenance-records`
- `POST /api/maintenance-records/generate-due`
- `GET /api/maintenance-records/{maintenanceRecordId}`
- `POST /api/maintenance-records/{maintenanceRecordId}/complete`
- `POST /api/maintenance-records/{maintenanceRecordId}/cancel`

Maintenance records schedule work against an active vehicle and an active maintenance plan assigned to that vehicle's group. Records can be scheduled, completed, or cancelled.

Scheduled records due now or earlier mark the vehicle as under maintenance until the record is completed or cancelled. The `/vehicles` and `/live` pages show a maintenance badge for those vehicles.

Due generation creates missing scheduled records when an active plan's next-due date, odometer marker, or engine-hour marker is reached by an active vehicle in an assigned group. It runs before maintenance record lists and dashboard summaries are returned, and can also be triggered explicitly with `POST /api/maintenance-records/generate-due`. Existing scheduled records prevent duplicate generated records for the same plan and vehicle.

Completion captures service timestamp, optional odometer meters, optional engine hours, optional cost, and notes. Completing a record advances the linked maintenance plan's next-due date, odometer, and engine-hour markers when the plan has matching intervals and the completion includes matching readings.

Use `maintenance-records.http` for local request examples.

## Geofence Management UI

Use `/geofences` in the browser to create and manage circle and polygon geofences.

The page supports:

- Create and edit geofence name/category
- Choose Circle or Polygon shape
- Enter circle center latitude, center longitude, and radius meters
- Click the map editor to set the circular geofence center
- Click the map editor in Polygon mode to add ordered vertices
- Remove or clear polygon vertices before saving
- Review existing circle and polygon geofences as context while editing
- Assign the geofence to one or more vehicle groups
- Activate or deactivate geofences

Geofences are assigned to vehicle groups, not directly to vehicles. A vehicle is covered by a geofence when it belongs to one of the assigned groups and the geofence is active.

Polygon rings are closed automatically. Do not add the first vertex again as the last vertex.

## Geofence Management APIs

Geofence management endpoints:

- `GET /api/geofences`
- `POST /api/geofences`
- `POST /api/geofences/polygon`
- `GET /api/geofences/{geofenceId}`
- `PATCH /api/geofences/{geofenceId}`
- `PATCH /api/geofences/{geofenceId}/polygon`
- `PATCH /api/geofences/{geofenceId}/status`

Geofences must be assigned to at least one vehicle group. Circle create and update requests include name, category, center latitude/longitude, radius meters, and vehicle group IDs. Polygon create and update requests include name, category, ordered vertices, and vehicle group IDs. Status changes currently support active/inactive management.

Geofence entry/exit events are generated internally from accepted telemetry for active circle and polygon geofences. Boundary changes are debounced before event rows are persisted, so brief GPS jitter near a boundary does not immediately create event history, realtime feed items, or alerts. Persisted entered/exited events are published to connected live tracking clients. Matching active alert rules create open alerts. Direct vehicle-level geofence assignment and advanced polygon editing such as drag handles, snapping, undo, and GeoJSON import/export are not implemented yet.

## Geofence Event History APIs

Geofence event history endpoints:

- `GET /api/geofence-events`
- `GET /api/geofence-events/export.csv`

Both endpoints require a signed-in user. They support optional `vehicleId`, `vehicleGroupId`, `geofenceId`, `eventType`, `from`, `to`, and `limit` query parameters.

`eventType` supports `GeofenceEntered` and `GeofenceExited`. Results include vehicle, vehicle group, plate number, geofence name/category, event timestamp, source telemetry record, and event coordinates.

CSV export uses the same filters and authorization scope as the JSON event list.

## Geofence Event History UI

Use `/geofence-events` in the browser to review stored geofence entry and exit history.

The page shows:

- Vehicle group, vehicle, geofence, event type, and date filters
- Apply and Reset controls
- Geofence event preview table
- CSV export for the current filters

The preview and export use the same authorization scope as the geofence event history APIs.

## Alerts

Use `/alerts` in the browser to review and act on alerts.

Use `/alert-rules` in the browser to create and manage geofence event, overspeed, idle, and offline alert rules.

The page supports:

- Create and edit rule name, severity, suppression window, and assigned vehicle groups
- Choose Geofence, Overspeed, Idle, or Offline rule type
- Configure geofence event mode for geofence rules
- Configure speed threshold kph for overspeed rules
- Configure idle threshold seconds for idle rules
- Configure offline threshold seconds for offline rules
- Activate, deactivate, and archive rules

Alert rule endpoints:

- `GET /api/alert-rules`
- `POST /api/alert-rules`
- `GET /api/alert-rules/{alertRuleId}`
- `PATCH /api/alert-rules/{alertRuleId}`
- `PATCH /api/alert-rules/{alertRuleId}/status`

Alert rules currently support geofence event rules, overspeed rules, idle rules, and offline rules.

Geofence event rules have a name, severity, geofence event mode, suppression window seconds, status, and assigned vehicle groups. Geofence event mode supports `Entered`, `Exited`, and `EnteredOrExited`.

Overspeed rules have a name, severity, speed threshold in kph, suppression window seconds, status, and assigned vehicle groups. Accepted telemetry creates an overspeed alert when the telemetry speed is greater than the rule threshold for the vehicle's group.

Idle rules have a name, severity, idle threshold seconds, suppression window seconds, status, and assigned vehicle groups. Accepted telemetry creates an idle alert when the projected latest vehicle state is `Idle` and the vehicle has remained idle for at least the configured threshold.

Offline rules have a name, severity, offline threshold seconds, suppression window seconds, status, and assigned vehicle groups. Offline state evaluation creates an offline alert when a vehicle's latest telemetry age reaches the configured threshold for the vehicle's group.

Accepted telemetry creates geofence alerts only when a persisted geofence entered/exited event matches an active rule assigned to the vehicle's group. The created alert uses the matching rule severity and stores the source rule ID for traceability.

`SuppressionWindowSeconds` prevents duplicate active alerts for the same rule, vehicle, optional geofence, and source type within the configured event-time window. Open and acknowledged alerts suppress later matches; resolved alerts do not. A value of `0` disables suppression beyond source-event idempotency.

Alert endpoints:

- `GET /api/alerts`
- `POST /api/alerts/{alertId}/acknowledge`
- `POST /api/alerts/{alertId}/resolve`
- `POST /api/alerts/{alertId}/assign-to-me`
- `POST /api/alerts/{alertId}/assign`
- `POST /api/alerts/{alertId}/unassign`
- `POST /api/alerts/{alertId}/notes`
- `POST /api/alerts/{alertId}/escalate`

Alert notification endpoints:

- `GET /api/alert-notifications`
- `POST /api/alert-notifications/{notificationId}/read`

`GET /api/alerts` supports optional `status`, `vehicleGroupId`, `vehicleId`, `sourceType`, `from`, `to`, and `limit` query parameters. Current source types include `GeofenceEvent`, `TelemetryOverspeed`, `TelemetryIdle`, and `TelemetryOffline`.

The `/alerts` page shows a compact in-app notification list, status, vehicle group, vehicle, source, and date filters; alert status/severity/source context; vehicle/geofence context; assignment, escalation, notes, timestamp, and coordinates; and actions to assign to yourself, assign to a selected active user, unassign, escalate, add notes, acknowledge, or resolve alerts.

Geofence entered/exited alerts are created automatically from debounced persisted geofence events when active matching alert rules exist. Overspeed alerts are created automatically from accepted telemetry when an active matching overspeed rule exists. Idle alerts are created automatically from accepted telemetry when the latest vehicle state remains idle beyond an active matching idle rule threshold. Offline alerts are created by latest-state offline evaluation when an active matching offline rule exists. New unsuppressed alerts create unread in-app notification records. Email/SMS/webhook delivery, automatic escalation policies, and schedules are not implemented yet.

## Trip History UI

Use `/trips` in the browser to review detected trip history.

The page shows:

- Group, vehicle, driver, status, and date filters
- Trip result list
- Selected trip metrics
- A MapLibre route map with start/end markers when stored route points exist
- Stored route point table
- CSV export for the current filters

The map uses app-served MapLibre GL JS/CSS and an OpenStreetMap-compatible raster tile source. Tile rendering still requires browser access to the tile provider. Trips without valid route coordinates keep the metrics and route point table visible and show a map empty state.

## Live Tracking APIs

Live tracking endpoints require a signed-in user:

- `GET /api/live/vehicles`
- `GET /api/live/vehicles/{vehicleId}`
- `GET /api/live/vehicles/{vehicleId}/trail`

`GET /api/live/vehicles` supports optional `status`, `vehicleGroupId`, `search`, and `limit` query parameters. Results include active vehicles with latest state when available, active driver/device summaries, and `Unknown` status for active vehicles that have not reported telemetry yet.

Trail requests support optional `limit` and `since` query parameters.

## Live Tracking UI

Use `/live` in the browser to open the dispatcher live tracking shell.

The page shows:

- Fleet status summary
- Search, status, and vehicle group filters
- Vehicle list
- Selected vehicle detail
- Maintenance availability badges for vehicles with due scheduled maintenance
- Recent telemetry trail
- Recent geofence event feed for events received during the current live session
- A MapLibre map panel with status-styled vehicle markers
- Selected vehicle highlighting and recent trail geometry
- A show/hide geofences toggle for active circle and polygon geofence overlays

The map uses app-served MapLibre GL JS/CSS and an OpenStreetMap-compatible raster tile source. Tile rendering still requires browser access to the tile provider. Vehicles without coordinates remain visible in the list but are omitted from the map. Active circle and polygon geofences are rendered as map overlays; when a vehicle group filter is selected, only geofences assigned to that group are shown.

The page shows a compact live connection state. When connected, accepted telemetry updates the vehicle list, status summary, map marker state, selected vehicle detail/trail, and recent geofence event feed without a page refresh. The SignalR browser client is served by the app, so this realtime connection does not require CDN access.

Scripted local checks can confirm sign-in, local map/realtime assets, and that `/live` returns `200 OK`, but map tile rendering and marker movement require an interactive browser because the map and realtime clients execute in browser JavaScript.

## Live Tracking SignalR

Realtime live tracking hub:

```text
/hubs/live-tracking
```

The hub requires a signed-in user. Clients can subscribe by organization, vehicle group, or vehicle. Accepted telemetry publishes:

```text
VehicleStateUpdated
GeofenceEventOccurred
```

The browser live tracking page connects to this hub after sign-in and subscribes to authorized organization updates.

`VehicleStateUpdated` includes `publishedAt`, which marks when the server created the update payload for SignalR publication. Browser diagnostics use it to estimate publish-to-browser latency.

## Not Implemented Yet

- Email/SMS/webhook notifications, automatic escalation policies, direct vehicle-level geofence assignment, advanced polygon editing tools, and distance-based geofence hysteresis buffers
