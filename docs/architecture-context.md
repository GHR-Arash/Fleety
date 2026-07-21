# Architecture Context

## Current Shape

- Fleety is a modular .NET application targeting `net10.0` in this workspace.
- The solution file is `Fleety.slnx`.
- The app is a modular monolith, not microservices.
- `Fleety.Web` hosts Blazor/Razor Pages, APIs, SignalR, authentication, dependency injection, and app composition.
- PostgreSQL is the initial persistence target.
- EF Core with `Npgsql.EntityFrameworkCore.PostgreSQL` is the persistence baseline.
- ASP.NET Core Identity is configured with `FleetyUser` and `FleetyRole` over `FleetyDbContext`.
- Organization administrators manage users through `OrganizationUserService` and Identity-backed repositories. Role claims use Identity roles; selected vehicle-group restrictions are stored as `fleety:vehicle_group_id` user claims and emitted into the signed-in principal.
- User management APIs live under authenticated `/api/users`; account password change is exposed at `/api/account/change-password`; organization settings are exposed at `/api/organization`.
- Protected Blazor pages exist at `/users` for organization administrators, `/organization` for organization administrators, and `/account` for all signed-in users.
- Authenticated requests check the current `FleetyUser.IsActive` flag and sign out inactive users.
- SignalR is the realtime delivery mechanism for live tracking.
- HTTP telemetry ingestion is first; MQTT is deferred.
- Vehicle groups are the first fleet asset and vehicle-group authorization boundary, exposed through authenticated `/api/vehicle-groups` endpoints and a basic Blazor page at `/vehicle-groups`.
- Vehicles are organization-scoped fleet assets assigned to a vehicle group, exposed through authenticated `/api/vehicles` create/list/detail/update/archive endpoints.
- Drivers are organization-scoped fleet actors exposed through authenticated `/api/drivers` create/list/detail/update/status/archive endpoints. Suspended drivers remain in active registry lists; archived drivers are excluded.
- Tracking devices are organization-scoped fleet assets exposed through authenticated `/api/devices` create/list/detail/status/rotate-secret endpoints. Secrets are stored only as PBKDF2-SHA256 hashes; plaintext is returned only on create/rotate.
- Driver and device assignments are persisted as history rows with nullable `EndedAt`; active reassignment requires ending the current active assignment first.
- Administrative asset and assignment changes write audit records through application services so API and Blazor UI paths share audit behavior.
- Audit records are append-only rows in `fleety.audit_records` with organization, actor user, action, target type/id, occurrence timestamp, and JSON metadata.
- `IAuditWriter` exposes an explicit save boundary for audit-only workflows; asset workflows still persist audit records through their existing repository save operations.
- Device credential material is excluded from audit metadata; tracking device create/rotate audit records do not store plaintext secrets or secret hashes.
- HTTP telemetry ingestion is exposed at `POST /api/ingestion/http/telemetry`.
- HTTP telemetry ingestion has process-local fixed-window rate limiting before payload parsing. It partitions by hashed `Authorization` header when present and falls back to remote IP; over-limit requests return `429 Too Many Requests` with `Retry-After`.
- Telemetry devices authenticate with `Authorization: DeviceKey {secret}`; this path is separate from ASP.NET Identity user auth.
- Accepted telemetry is persisted in `fleety.telemetry_records` with device timestamp and server receipt timestamp.
- Telemetry idempotency is enforced per organization/tracking device/idempotency key.
- HTTP ingestion resolves the active device-to-vehicle assignment at receipt time and stores the resolved vehicle ID.
- Accepted telemetry is applied to `fleety.latest_vehicle_states` as one row per organization/vehicle.
- Accepted telemetry is applied to online trip detection after latest-state projection. Moving telemetry starts a trip, valid coordinates append route points, and stopped telemetry beyond the configured stop gap completes the active trip.
- Trips are persisted in `fleety.trips`; route points are persisted in `fleety.trip_route_points`.
- Latest vehicle state status rules live in `Fleety.Processing`: moving, idle, stopped, offline, and unknown.
- Online trip detection rules live in `Fleety.Processing.Trips` and depend on `ITripRepository` from `Fleety.Application.Trips`.
- Trip history reads use `TripHistoryService` and `ITripHistoryRepository` from `Fleety.Application.Trips`; EF projections live in `Fleety.Infrastructure.Trips.TripHistoryRepository`.
- Out-of-order telemetry is still stored as telemetry history but does not regress latest vehicle state.
- Trip history APIs are exposed at `/api/trips`, `/api/trips/{tripId}`, and `/api/trips/{tripId}/route`.
- Trip history APIs are authenticated, organization-scoped, and narrowed by vehicle-group claims when present.
- Trip CSV export is exposed at authenticated `GET /api/trips/export.csv` and accepts the same filters as trip history list reads.
- `TripCsvExportService` reuses `TripHistoryService.ListAsync`, so exported rows follow the same organization and vehicle-group authorization behavior as the visible trip list.
- Trip recalculation is exposed at authenticated `POST /api/trips/{tripId}/recalculate`.
- `TripRecalculationService` reuses `TripHistoryService.GetAsync` for organization and vehicle-group authorization, appends a `Trip.RecalculationRequested` audit record, loads the persisted trip plus telemetry in the current trip time window, rebuilds route points and derived distance/timing fields, persists the mutation, and returns the updated trip detail.
- Trip recalculation does not split, merge, or create trips across adjacent telemetry windows.
- Circle and polygon geofence management foundation is implemented in `Fleety.Domain.Geofences`, `Fleety.Application.Geofences`, and `Fleety.Infrastructure.Geofences`.
- Geofences are organization-owned, assigned to one or more vehicle groups, and persisted in `fleety.geofences` plus `fleety.geofence_vehicle_group_assignments`. Polygon vertices are persisted in `fleety.geofence_polygon_vertices`.
- Geofence management APIs are exposed at authenticated `/api/geofences` endpoints for list, circle create/update, polygon create/update, detail, and status changes.
- Geofence management UI exists at `/geofences`; it is a protected Blazor interactive server page that calls `GeofenceService` and `VehicleGroupService` directly, supports circle and polygon create/edit, map click-to-set-center circle editing, map click-to-add polygon vertices, polygon vertex removal/clear controls, vehicle-group assignment checkboxes, and active/inactive status changes.
- Accepted telemetry is applied to `Fleety.Processing.Geofences.GeofenceProcessor` after trip processing.
- Geofence processing evaluates active group-assigned circle and polygon geofences for the telemetry vehicle and persists one `fleety.geofence_vehicle_states` row per organization/vehicle/geofence.
- First geofence observation establishes inside/outside state without emitting an event; newer telemetry transitions start a pending inside/outside candidate in `fleety.geofence_vehicle_states`.
- `GeofenceProcessor` confirms a pending geofence transition only after the configured debounce window, then emits one `GeofenceEntered` or `GeofenceExited` row using the confirming telemetry record. Out-of-order telemetry does not mutate stable or pending geofence state.
- Geofence event history reads use `GeofenceEventHistoryService` and `IGeofenceEventHistoryRepository` from `Fleety.Application.Geofences`; EF projections live in `Fleety.Infrastructure.Geofences.GeofenceEventHistoryRepository`.
- Geofence event history APIs are exposed at authenticated `GET /api/geofence-events` and `GET /api/geofence-events/export.csv`.
- Geofence event history reads accept optional vehicle, vehicle group, geofence, event type, date range, and limit filters; reads are organization-scoped and narrowed by vehicle-group claims when present.
- Geofence event CSV export reuses `GeofenceEventHistoryService.ListAsync`, so exported rows follow the same authorization behavior as the JSON list.
- Geofence event history UI exists at `/geofence-events`; it is a protected Blazor interactive server page that loads vehicle-group, vehicle, and geofence filter options, calls `GeofenceEventHistoryService` for a bounded preview, and links to geofence event CSV export for the current filters.
- `/live` loads active circle and polygon geofences through `GeofenceService`, filters overlays by the selected vehicle group when present, and passes geofence map state into `LiveMap`.
- `LiveMap.razor.js` renders circular geofences as approximate radius-true GeoJSON polygons and stored polygon geofences from ordered vertices, with fill/outline layers, labels, and click popups. Geofence layers are below vehicle and trail layers.
- Geofence alert workflow foundation is implemented in `Fleety.Domain.Alerts`, `Fleety.Application.Alerts`, and `Fleety.Infrastructure.Alerts`.
- Alerts are persisted in `fleety.alerts` with organization, vehicle, vehicle group, source type/event ID, optional geofence and telemetry source IDs, status lifecycle fields, optional assignee, escalation state, timestamp, and coordinates. Alert notes are persisted in `fleety.alert_notes`.
- Accepted telemetry creates open geofence alerts from persisted geofence entered/exited events only when active geofence alert rules assigned to the vehicle's group match the event mode. Source event IDs are unique per organization/source type to prevent duplicate alerts from the same geofence event.
- Accepted telemetry also evaluates active overspeed alert rules assigned to the vehicle's group and creates an open telemetry-sourced alert when speed exceeds the configured kph threshold.
- Accepted telemetry also evaluates active idle alert rules assigned to the vehicle's group after latest-state projection and creates an open telemetry-sourced alert when the projected state is `Idle` for at least the configured duration threshold.
- Offline state evaluation creates open telemetry-sourced alerts when active offline rules assigned to the vehicle's group match the latest state's telemetry age threshold.
- Alert rule management foundation is implemented for geofence event, overspeed, idle, and offline rules.
- Alert rules are persisted in `fleety.alert_rules` with assigned vehicle groups in `fleety.alert_rule_vehicle_group_assignments`; rules include type, severity, geofence event mode, optional speed threshold kph, optional idle threshold seconds, optional offline threshold seconds, suppression window, status, and timestamps.
- Alert rule management APIs are exposed at authenticated `/api/alert-rules` endpoints for list, create, detail, update, and status changes.
- Alert rule management UI exists at `/alert-rules`; it is a protected Blazor interactive server page that calls `AlertRuleService` and `VehicleGroupService` directly, supports geofence event, overspeed, idle, and offline create/edit forms, vehicle-group assignment, and active/inactive/archive status actions.
- Geofence alert rule evaluation runs in `Fleety.Processing.Alerts.GeofenceAlertCreator`; matching active rules create rule-linked alerts using the rule severity.
- Duplicate alert suppression checks active open/acknowledged alerts for the same organization, rule, vehicle, optional geofence, source type, and event-time window. Resolved alerts do not suppress later alerts.
- Alert list and action APIs are exposed at authenticated `/api/alerts`, `/api/alerts/{alertId}/acknowledge`, `/api/alerts/{alertId}/resolve`, `/api/alerts/{alertId}/assign-to-me`, `/api/alerts/{alertId}/assign`, `/api/alerts/{alertId}/unassign`, `/api/alerts/{alertId}/notes`, and `/api/alerts/{alertId}/escalate`.
- Alert reads and actions are organization-scoped and narrowed by vehicle-group claims when present.
- Alert selected-user assignment validates the assignee is an active `FleetyUser` in the current organization.
- Protected `/alerts` UI lists and filters alerts and supports acknowledge, resolve, assign to me, assign to selected user, unassign, add note, and manual escalate actions.
- In-app alert notifications are persisted in `fleety.alert_notifications` when alert creators create a new unsuppressed alert.
- Alert notification APIs are exposed at authenticated `GET /api/alert-notifications` and `POST /api/alert-notifications/{notificationId}/read`; `/alerts` shows a compact notification list.
- External notification channels, active schedule evaluation, multi-level escalation policy, and distance-based geofence hysteresis buffers are still deferred.
- Vehicle activity CSV export is exposed at authenticated `GET /api/reports/vehicle-activity.csv` and accepts optional `vehicleGroupId`, `from`, `to`, and `limit` filters.
- Focused report CSV exports are exposed at authenticated `GET /api/reports/idle-vehicles.csv`, `/api/reports/offline-vehicles.csv`, `/api/reports/driver-activity.csv`, and `/api/reports/maintenance.csv`.
- `VehicleActivityReportService` enforces current organization and vehicle-group authorization, then reads report rows through `IVehicleActivityReportRepository`.
- Idle, offline, and driver activity exports reuse `VehicleActivityReportService.ListAsync`; maintenance CSV export reuses `MaintenanceRecordService.ListAsync`.
- Report and dashboard date-only filters resolve through the current organization's default timezone via `OrganizationTimeZoneService`; existing offset-based `from`/`to` query parameters remain supported.
- Report CSV timestamp values are formatted in the organization timezone. Invalid legacy timezone values fall back to UTC for reporting reads, while organization settings updates reject unrecognized timezone IDs.
- `VehicleActivityReportRepository` projects active vehicles with latest state, active driver assignment, and overlapping trip aggregates from EF Core.
- Vehicle activity report repository coverage uses relational SQLite infrastructure tests to exercise projection, organization/group filtering, active driver joins, latest state joins, and period aggregate behavior.
- Vehicle activity `DurationSeconds` is clipped to the requested period; `DistanceMeters` uses stored trip route points for in-window route segments when a period filter is supplied, and falls back to stored full-trip distance when route data inside the period is too sparse.
- Dashboard summary is exposed at authenticated `GET /api/dashboard/summary` through `DashboardSummaryService` and `IDashboardSummaryRepository`.
- `DashboardSummaryService` enforces current organization and vehicle-group authorization before querying fleet/trip/alert/status metrics.
- `DashboardSummaryRepository` computes dashboard metrics directly from EF source tables for now; maintenance due count and unavailable vehicle count use scheduled maintenance records due at the evaluated time.
- Dashboard UI exists at protected `/dashboard`; it calls `DashboardSummaryService` directly, supports vehicle group/date filters, renders summary cards and panels, and follows source drill-through links from `DashboardSummaryDto`.
- Maintenance plan foundation is implemented in `Fleety.Domain.Maintenance`, `Fleety.Application.Maintenance`, and `Fleety.Infrastructure.Maintenance`.
- Maintenance plans are organization-owned, assigned to one or more vehicle groups, and persisted in `fleety.maintenance_plans` plus `fleety.maintenance_plan_vehicle_group_assignments`.
- Maintenance plans support calendar interval days, odometer interval meters, and engine-hour intervals; at least one trigger is required. Plans also store nullable next-due date, odometer, and engine-hour markers.
- Maintenance plan APIs are exposed at authenticated `/api/maintenance-plans` endpoints for list, detail, create, update, and active/inactive/archive status changes.
- Maintenance plan reads and writes are organization-scoped and narrowed by vehicle-group claims when present.
- Maintenance records are implemented in `Fleety.Domain.Maintenance`, `Fleety.Application.Maintenance`, and `Fleety.Infrastructure.Maintenance`.
- Maintenance records are organization-owned, tied to a maintenance plan, vehicle, and event-time vehicle group, and persisted in `fleety.maintenance_records`.
- Maintenance record APIs are exposed at authenticated `/api/maintenance-records` endpoints for list, detail, create, complete, and cancel.
- Maintenance record reads/actions are organization-scoped and narrowed by the record's stored vehicle group when present.
- Completing a maintenance record stores service timestamp, optional odometer, optional engine hours, optional cost, notes, and advances the linked plan next-due markers from configured intervals.
- Maintenance UI exists at `/maintenance`; it is a protected Blazor interactive server page that calls `MaintenancePlanService`, `MaintenanceRecordService`, `VehicleGroupService`, and `VehicleService` directly.
- `/maintenance` supports plan create/edit/status/archive, record scheduling, scheduled-record completion/cancellation, vehicle-group/status filters, and next-due/readings display.
- Due scheduled maintenance records mark vehicles as under maintenance in vehicle registry and live tracking read models until the record is completed or cancelled.
- `MaintenanceDueGenerationService` creates missing scheduled maintenance records when active plan next-due date, odometer, or engine-hour markers are reached by active vehicles in assigned groups.
- Maintenance due generation is idempotent per active plan/vehicle while a scheduled record already exists, respects vehicle-group authorization, runs before maintenance record list reads and dashboard summary reads, and is exposed at `POST /api/maintenance-records/generate-due`.
- Live tracking read APIs are exposed at `/api/live/vehicles`, `/api/live/vehicles/{vehicleId}`, and `/api/live/vehicles/{vehicleId}/trail`.
- Live tracking APIs read active vehicles, latest state, active device/driver assignments, and recent telemetry trail through `LiveTrackingService`.
- Live tracking list/detail/trail reads are organization-scoped and narrowed by vehicle-group claims when present.
- SignalR live tracking hub is exposed at `/hubs/live-tracking`.
- Accepted telemetry publishes `VehicleStateUpdated` after telemetry persistence and latest state projection complete.
- Accepted telemetry also publishes persisted geofence transitions as `GeofenceEventOccurred` after geofence processing saves entered/exited events.
- SignalR subscriptions support organization, vehicle group, and vehicle groups; restricted users are narrowed to vehicle-group claim access.
- Asset registry UI pages exist at `/vehicles`, `/drivers`, `/devices`, and `/assignments`; they are protected Blazor interactive server pages that call application services directly.
- Live tracking UI exists at `/live`; it is a protected Blazor interactive server page that calls `LiveTrackingService` and `VehicleGroupService` directly, applies in-memory filters, renders a status summary/list/detail/trail layout, and hosts a MapLibre map component.
- `/live` shows maintenance availability badges in the fleet summary, vehicle list, and selected vehicle detail when a vehicle has due scheduled maintenance.
- Trip history UI exists at `/trips`; it is a protected Blazor interactive server page that calls `TripHistoryService` plus registry services for filter options, renders filters/list/detail metrics, shows stored route points in a table, hosts a trip route map component, and links to trip CSV export for the current filters.
- Reports UI exists at `/reports`; it is a protected Blazor interactive server page that loads vehicle-group filter options, calls `VehicleActivityReportService` for a bounded vehicle activity preview, computes summary cards from the current preview rows, and links to vehicle activity, idle vehicle, offline vehicle, driver activity, and maintenance CSV exports for the current group/date filters.
- Dashboard UI exists at `/dashboard`; it is a protected Blazor interactive server page that loads vehicle-group filter options, calls `DashboardSummaryService`, and renders fleet/trip/alert/maintenance overview panels with source drill-through links.
- Maintenance UI exists at `/maintenance`; it is a protected Blazor interactive server page for plan and record management.
- Phase 5 dashboard, reports, and maintenance basics are complete; Phase 6 should start with hardening, observability, performance, security, backup/restore, and release-readiness work.
- The compressed Phase 6 alpha-readiness pass is complete for `v0.1.0-alpha.2` candidacy. It includes health checks, latency metrics, browser live latency probes, 1,000-vehicle MVP-load evidence, ingestion outcome metrics, processing failure metrics, focused security review, and process-local telemetry ingestion rate limiting.
- Deferred beyond alpha.2: distributed/shared metrics, durable processing retry, observability dashboard UI, automated backup/restore jobs, retention enforcement workers, and security-header/CSP hardening.
- Operational health endpoints are anonymous: `/health/live` reports web-process liveness, and `/health/ready` reports readiness with PostgreSQL connectivity through `IOperationalHealthProbe`.
- Authenticated operational telemetry latency metrics are exposed at `GET /api/operations/telemetry-latency`.
- Authenticated HTTP telemetry ingestion outcome metrics are exposed at `GET /api/operations/telemetry-ingestion`.
- Authenticated post-persistence telemetry processing failure metrics are exposed at `GET /api/operations/telemetry-processing`.
- `SignalRLiveTrackingUpdatePublisher` records accepted telemetry receive-to-publish timings through `IOperationalTelemetryMetrics` after `VehicleStateUpdated` fanout succeeds. The initial implementation is process-local and resets on restart.
- `HttpTelemetryIngestionEndpoint` records process-local ingestion outcome counters through `IOperationalTelemetryMetrics` for accepted and rejected HTTP telemetry requests, including malformed JSON/body failures handled before `HttpTelemetryIngestionService`.
- Rate-limited telemetry requests record a `RateLimited` ingestion outcome.
- `HttpTelemetryIngestionService` records process-local processing failure counters through `IOperationalTelemetryMetrics` around latest-state projection, driver assignment lookup, trip processing, alert creation, geofence processing, geofence realtime publishing, and live tracking publishing stages.
- `VehicleStateUpdated` includes `PublishedAt` so browser probes can compare server publication time to browser receipt time.
- `TripRouteMap.razor` owns MapLibre JS interop lifecycle through a collocated `TripRouteMap.razor.js` module. The JS adapter serves MapLibre GL JS/CSS from `wwwroot/vendor/maplibre`, uses an OpenStreetMap-compatible raster tile style, renders selected trip route GeoJSON, and marks route start/end points.
- `LiveMap.razor` owns MapLibre JS interop lifecycle through a collocated `LiveMap.razor.js` module. The JS adapter serves MapLibre GL JS/CSS from `wwwroot/vendor/maplibre`, uses an OpenStreetMap-compatible raster tile style, renders vehicle and trail GeoJSON sources/layers, and disposes map resources when the Blazor component is disposed.
- `GeofenceEditorMap.razor` owns MapLibre JS interop lifecycle through a collocated `GeofenceEditorMap.razor.js` module. The JS adapter serves MapLibre GL JS/CSS locally, renders draft and context circle/polygon geofences, and reports map clicks back to Blazor as center coordinate updates or polygon vertex additions.
- `/live` connects to `/hubs/live-tracking` from the browser through collocated `LiveTracking.razor.js`, serves the SignalR browser client from `wwwroot/vendor/signalr`, subscribes to organization updates, and calls back into the Blazor component for vehicle state updates and realtime geofence event feed updates.
- `LiveTracking.razor.js` exposes browser-local live update diagnostics through `window.__fleetyLiveTrackingDiagnostics.snapshot` and dispatches `fleety:live-vehicle-state-updated` after each vehicle state update is applied to the Blazor page.
- `package.json` and `package-lock.json` pin the Playwright dependency for the local live latency probe. `npm run playwright:install` installs managed Chromium when the CDN is reachable, `npm run probe:live-latency` runs the single-update probe, and `npm run probe:live-latency:mvp-load` runs the 1,000-vehicle sample.
- `scripts/live-latency-probe.mjs` is the local runtime harness for the browser diagnostics hook. It expects a running Development app and PostgreSQL, then seeds disposable probe fleet assets, opens `/live`, posts telemetry with optional bounded concurrency, and emits JSON latency evidence with browser event counts, missed updates, unique updated vehicles, and latency distribution summaries. It can use `FLEETY_PROBE_BROWSER_EXECUTABLE_PATH` when Playwright's managed Chromium download is unavailable.
- Slice 64 local MVP-load evidence passed with local Chrome: 1,000 telemetry posts accepted, 1,000 unique browser-applied live updates observed, zero missed updates, receive-to-browser p95 `5863 ms`, publish-to-browser p95 `34 ms`, and browser-apply p95 `48.7 ms`.
- EF Core migrations are the schema evolution path. Migration history is stored in the `fleety` schema.
- Development-only bootstrap/sign-in endpoints exist under `/dev/*` to seed a local organization administrator and issue the Identity application cookie for manual UI checks.
- Development bootstrap applies EF Core migrations before seeding local organization/user/role data.
- Development local auth stores Data Protection keys under `.artifacts/data-protection-keys` and disables cookie security-stamp validation until production account/session management is added.
- Production account/session hardening is still needed for forced session refresh after role/group changes, password policy UX, invitations, and external OIDC if required.

## Projects

- `src/Fleety.Domain`: core domain types and business rules. No Fleety project dependencies.
- `src/Fleety.Application`: use cases, ports, DTO boundaries, authorization contracts. Depends on Domain.
- `src/Fleety.Infrastructure`: persistence and external adapters. Depends on Application and Domain.
- `src/Fleety.Ingestion`: telemetry protocol entry points and normalization. Depends on Application.
- `src/Fleety.Processing`: vehicle state and future trip/event/alert processing. Depends on Application and Domain.
- `src/Fleety.Web`: UI, APIs, SignalR hubs, auth, and composition. Depends on Application, Infrastructure, Ingestion, and Processing.

## Tests

- `tests/Fleety.Domain.Tests`
- `tests/Fleety.Application.Tests`
- `tests/Fleety.Infrastructure.Tests`
- `tests/Fleety.Ingestion.Tests`
- `tests/Fleety.Processing.Tests`
- `tests/Fleety.E2E.Tests`

## Canonical Commands

```powershell
dotnet restore Fleety.slnx
dotnet build Fleety.slnx --no-restore
dotnet test Fleety.slnx --no-build
dotnet run --project src/Fleety.Web/Fleety.Web.csproj --urls http://127.0.0.1:5128
```

## Local Database

Start PostgreSQL for local development:

```powershell
docker compose up -d postgres
```

Default development connection string:

```text
Host=localhost;Port=5432;Database=fleety_dev;Username=fleety;Password=fleety
```

Application configuration key:

```text
ConnectionStrings:Fleety
```

Apply migrations:

```powershell
.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj
```

Add a migration:

```powershell
.\scripts\ef.ps1 migrations add <Name> --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj --output-dir Persistence\Migrations
```

## Guardrails

- Organization isolation is mandatory on all tenant-owned reads and writes.
- Authenticated request context is exposed through `ICurrentOrganizationContext`.
- Vehicle-group authorization must be enforced server-side.
- Device credentials are separate from user credentials.
- Device API DTOs must not expose plaintext secrets or secret hashes.
- Assignment history must be ended, not overwritten or deleted.
- Audit records must be appended from shared application workflows, not individual UI components.
- Audit metadata must not include device plaintext secrets or secret hashes.
- Raw device protocol details must not leak into domain entities.
- Store both device timestamp and server receipt timestamp for telemetry.
- Device telemetry endpoints must not require user cookie authentication.
- Duplicate telemetry with the same device and idempotency key must not create another row.
- Latest vehicle state must only advance from newer device timestamps.
- Trip and report exports must reuse authorized application query paths and must not bypass organization or vehicle-group restrictions.
- Feature work starts in Phase 1; Phase 0 only establishes skeleton, docs, commands, and guardrails.
- Vehicle group APIs are organization-scoped through `ICurrentOrganizationContext`.
- Development bootstrap endpoints must remain gated to Development and must not become production registration/user-management.
- Re-enable normal Identity cookie security-stamp validation when production account/session management is introduced.
- Final Phase 1 automated verification uses `.artifacts\release-bin-phase01-final\`; avoid the default output path when stale testhost locks are present.
