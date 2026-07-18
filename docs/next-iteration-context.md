# Next Iteration Context

## Current State

- Phase 0 foundation has been executed in the workspace.
- `Fleety.slnx` contains source and test projects.
- Blazor/Razor Pages web host exists in `src/Fleety.Web`.
- Skeleton contracts exist for organization context, module markers, ingestion defaults, and processing module identity.
- EF Core/Npgsql persistence foundation exists with `FleetyDbContext`.
- ASP.NET Core Identity foundation exists with organization-scoped `FleetyUser`, `FleetyRole`, default role constants, and `/api/me`.
- Vehicle group domain, persistence mapping, application service, EF repository, authenticated APIs, and basic Blazor management page exist.
- Development-only `/dev/bootstrap`, `/dev/sign-in`, and `/dev/sign-out` endpoints exist for local manual verification.
- PostgreSQL-backed manual verification of development bootstrap, sign-in, `/api/me`, `/vehicle-groups`, vehicle-group create, and list is complete.
- Development local auth uses project-local Data Protection keys and disables security-stamp validation until production account/session management is in scope.
- Vehicle registry domain, EF mapping, repository/application service, and authenticated `/api/vehicles` create/list/detail/update/archive APIs exist with automated tests.
- EF Core migrations are configured with a repo-local `dotnet-ef` manifest and `scripts/ef.ps1`; migration history is stored in the `fleety` schema.
- Development bootstrap applies migrations before seeding.
- Vehicle registry is manually verified against PostgreSQL for create/detail/update/archive and active-list exclusion.
- Driver registry domain, EF mapping, repository/application service, authenticated `/api/drivers` create/list/detail/update/status/archive APIs, migrations, tests, and PostgreSQL manual verification are complete.
- Tracking device registry domain, EF mapping, repository/application service, authenticated `/api/devices` create/list/detail/status/rotate-secret APIs, `AddTrackingDevices` migration, tests, and PostgreSQL manual verification are complete.
- Driver/device assignment workflows are complete with persisted history, authenticated APIs, `AddAssignments` migration, tests, and PostgreSQL manual verification.
- Asset registry UI pages are implemented at `/vehicles`, `/drivers`, `/devices`, and `/assignments` with protected Blazor interactive server pages.
- Slice 02E artifacts live in `tasks/slice-02e-plan.md` and `tasks/slice-02e-todo.md`.
- Administrative audit logging is implemented for asset and assignment write workflows.
- Audit records are persisted in `fleety.audit_records` with organization, actor, action, target, timestamp, and JSON metadata; device secrets and hashes are excluded from audit metadata.
- Slice 02F artifacts live in `tasks/slice-02f-plan.md` and `tasks/slice-02f-todo.md`.
- HTTP telemetry ingestion is implemented at `POST /api/ingestion/http/telemetry` with device-key authentication, idempotency, active assignment resolution, and normalized PostgreSQL persistence.
- Telemetry records are stored in `fleety.telemetry_records`; duplicate idempotency keys are unique per organization/tracking device.
- Slice 03 artifacts live in `tasks/slice-03-plan.md` and `tasks/slice-03-todo.md`.
- Latest vehicle state projection is implemented in Slice 04.
- Accepted telemetry updates `fleety.latest_vehicle_states` through `Fleety.Processing`.
- Status rules cover moving, idle, stopped, offline, and unknown.
- Out-of-order telemetry is persisted as history but does not regress the latest state row.
- Slice 04 artifacts live in `tasks/slice-04-plan.md` and `tasks/slice-04-todo.md`.
- Live tracking APIs are implemented in Slice 05:
  - `GET /api/live/vehicles`
  - `GET /api/live/vehicles/{vehicleId}`
  - `GET /api/live/vehicles/{vehicleId}/trail`
- Live tracking reads include latest state, active device assignment/device summary, active driver assignment/driver summary, and recent telemetry trail.
- Live tracking APIs are authenticated, organization-scoped, and narrowed by vehicle-group claims when present.
- Slice 05 artifacts live in `tasks/slice-05-plan.md` and `tasks/slice-05-todo.md`.
- SignalR live tracking hub is implemented in Slice 06 at `/hubs/live-tracking`.
- Hub clients can subscribe by organization, vehicle group, or vehicle; restricted users are narrowed by vehicle-group claims.
- Accepted telemetry publishes `VehicleStateUpdated` after latest state projection succeeds.
- Slice 06 artifacts live in `tasks/slice-06-plan.md` and `tasks/slice-06-todo.md`.
- Live tracking UI shell is implemented in Slice 07 at `/live`.
- The `/live` page includes a status summary, search/status/group filters, vehicle list, MapLibre map panel, selected vehicle detail, and recent trail list.
- Slice 07 artifacts live in `tasks/slice-07-plan.md` and `tasks/slice-07-todo.md`.
- MapLibre markers and selected-vehicle trails are implemented in Slice 08 on `/live`.
- The `/live` map renders vehicles with valid coordinates as status-styled MapLibre layers, highlights the selected vehicle, and renders recent trail points/line.
- Slice 08 artifacts live in `tasks/slice-08-plan.md` and `tasks/slice-08-todo.md`.
- SignalR browser updates are implemented in Slice 09 on `/live`.
- The `/live` page connects to `/hubs/live-tracking`, displays connection state, applies `VehicleStateUpdated` to list/status/map state, and refreshes selected detail/trail for the selected vehicle.
- Slice 09 artifacts live in `tasks/slice-09-plan.md` and `tasks/slice-09-todo.md`.
- Final Phase 1 verification is complete in Slice 10.
- Final automated verification passes with `.artifacts\release-bin-phase01-final\`: restore succeeds, Release build succeeds, and 183/183 tests pass.
- Local PostgreSQL migration verification passes; the database is already up to date.
- Development runtime check confirms bootstrap/sign-in works and signed-in `/live` returns `200 OK`. Interactive browser verification confirms the live map works after SignalR and MapLibre browser assets were served locally.
- Slice 11 trip detection foundation is implemented.
- `AddTrips` migration adds `fleety.trips` and `fleety.trip_route_points`.
- Accepted telemetry invokes online trip processing after telemetry persistence and latest-state projection.
- Moving telemetry starts a trip, valid coordinates append route points, and stopped telemetry beyond the configured stop duration completes the active trip.
- Focused Slice 11 verification passes with `.artifacts\release-bin-slice11\`: Domain 49/49, Processing 16/16, Infrastructure 20/20, and E2E 68/68.
- Slice 12 trip history APIs and UI are implemented.
- Trip history endpoints exist at `GET /api/trips`, `GET /api/trips/{tripId}`, and `GET /api/trips/{tripId}/route`.
- Trip reads are authenticated, organization-scoped, and narrowed by vehicle-group claims when present.
- Protected `/trips` UI lists historical trips with group, vehicle, driver, status, and date filters and shows selected trip metrics plus route points.
- Slice 12 verification passes with `.artifacts\release-bin-slice12\`: Release build succeeds and full Release suite passes 208/208 tests.
- Slice 13 trip route map UI is implemented on `/trips`.
- The selected trip route map renders stored route points as a MapLibre route line with start/end markers and empty/error overlays.
- Slice 13 verification passes with `.artifacts\release-bin-slice13\`: Release build succeeds and full Release suite passes 209/209 tests. Runtime smoke confirms signed-in `/trips` returns `200`, trip map markup is present, and the map JS module is served.
- Slice 14 trip CSV export is implemented.
- `GET /api/trips/export.csv` returns a CSV attachment for the same filters as `GET /api/trips`.
- `/trips` includes an export action for the current filter state.
- CSV export rows reuse `TripHistoryService.ListAsync`, so organization and vehicle-group authorization match trip list reads.
- Slice 14 verification passes with `.artifacts\release-bin-slice14\`: Release build succeeds, E2E Release passes 79/79, and full Release suite passes 218/218 tests.
- Slice 15 vehicle activity CSV export is implemented.
- `GET /api/reports/vehicle-activity.csv` returns a CSV attachment for authorized active vehicles with active driver, latest status/timestamps, and trip aggregates.
- `/trips` includes a temporary vehicle activity export action until a reports page exists.
- Slice 15 verification passes with `.artifacts\release-bin-slice15\`: Release build succeeds, E2E Release passes 84/84, and full Release suite passes 230/230 tests.
- Slice 16 vehicle activity report correctness is implemented.
- `VehicleActivityReportRepository` now has direct relational infrastructure tests for projection, organization/group filtering, active driver/latest state joins, and period aggregate behavior.
- Vehicle activity `DurationSeconds` is clipped to the requested period; `DistanceMeters` uses stored trip route points for in-window route segments when period route data is sufficient, with stored full-trip distance fallback for sparse route data.
- Slice 16 verification passes with `.artifacts\release-bin-slice16\`: Release build succeeds with 0 warnings, Infrastructure Release passes 25/25, and full Release suite passes 235/235 tests.
- Slice 17 trip recalculation foundation is implemented.
- `POST /api/trips/{tripId}/recalculate` is authenticated, organization-scoped, narrowed by vehicle-group claims, writes a `Trip.RecalculationRequested` audit record, and returns the current trip detail.
- Slice 17 intentionally does not replay telemetry or mutate stored trips, route points, distance, duration, or status.
- Slice 17 verification passes with `.artifacts\release-bin-slice17\`: Release build succeeds with 0 warnings and full Release suite passes 243/243 tests.
- Slice 18 reports entry point is implemented.
- Protected `/reports` exposes vehicle activity CSV export controls with vehicle group and date filters.
- `/trips` now keeps only trip history and trip CSV export; the temporary vehicle activity export action moved to `/reports`.
- Slice 18 verification passes with `.artifacts\release-bin-slice18\`: Release build succeeds with 0 warnings and full Release suite passes 246/246 tests.
- Slice 19 vehicle activity report preview is implemented.
- `VehicleActivityReportService.ListAsync` exposes the same authorized query path used by CSV export.
- Protected `/reports` now renders a vehicle activity preview table with Apply/Reset filters and CSV export for the same selected filters.
- Slice 19 verification passes with `.artifacts\release-bin-slice19\`: Release build succeeds with 0 warnings and full Release suite passes 249/249 tests.
- Slice 20 historical activity dashboard cards are implemented.
- `/reports` computes vehicles shown, active trips, completed trips, total distance, and total duration from the currently loaded authorized preview rows.
- Slice 20 verification passes with `.artifacts\release-bin-slice20\`: Release build succeeds with 0 warnings and full Release suite passes 249/249 tests.
- Slice 21 route-point-derived in-window distance is implemented for vehicle activity reports.
- `VehicleActivityReportRepository` calculates period `DistanceMeters` from stored trip route point segments when enough in-window route points exist; it keeps stored full-trip distance for no-period queries and sparse period route data.
- Slice 21 verification passes with `.artifacts\release-bin-slice21\`: Release build succeeds with 0 warnings and full Release suite passes 252/252 tests.
- Slice 22 circular geofence foundation is implemented.
- Slice 22 introduced organization-scoped circular geofences assigned to vehicle groups, persisted through EF, and exposed through authenticated `/api/geofences` list/create/detail/update/status endpoints.
- Slice 22 verification passes with `.artifacts\release-bin-slice22\`: Release build succeeds with 0 warnings and full Release suite passes 271/271 tests.
- EF migration files for Slice 22 were added manually because the EF CLI migration command was blocked by NuGet repository signature metadata network access in this environment.
- Slice 23 geofence event processing is implemented.
- Accepted telemetry now invokes `GeofenceProcessor` after trip processing, evaluates active group-assigned circular geofences, persists state in `fleety.geofence_vehicle_states`, and emits `fleety.geofence_events` only for entered/exited transitions after the first observation.
- Slice 23 focused verification passes with `.artifacts\debug-bin-slice23-domain\`, `.artifacts\debug-bin-slice23-processing\`, `.artifacts\debug-bin-slice23-infra\`, and `.artifacts\debug-bin-slice23-e2e\`: Domain 68/68, Processing 22/22, Infrastructure 30/30, and E2E 99/99.
- Slice 23 final verification passes with `.artifacts\release-bin-slice23\`: Release build succeeds with 0 warnings and full Release suite passes 287/287 tests.
- EF migration files for Slice 23 were added manually after the previous EF CLI migration generation path was blocked by NuGet repository signature metadata network access in this environment.
- Slice 24 geofence event history APIs and CSV export are implemented.
- `GET /api/geofence-events` and `GET /api/geofence-events/export.csv` expose stored geofence events with vehicle/geofence context, optional filters, organization scoping, and vehicle-group authorization.
- Slice 24 focused verification passes with `.artifacts\debug-bin-slice24-app\`, `.artifacts\debug-bin-slice24-infra\`, and `.artifacts\debug-bin-slice24-e2e\`: Application 72/72, Infrastructure 33/33, and E2E 104/104.
- Slice 24 final verification passes with `.artifacts\release-bin-slice24\`: Release build succeeds with 0 warnings and full Release suite passes 304/304 tests.
- Slice 25 geofence event history UI is implemented.
- Protected `/geofence-events` renders vehicle group, vehicle, geofence, event type, and date filters; a bounded event preview table; Apply/Reset controls; and a CSV export link to `/api/geofence-events/export.csv` for the selected filters.
- Slice 25 focused E2E verification passes with `.artifacts\debug-bin-slice25-e2e\`: 107/107 tests passing.
- Slice 25 final verification passes with `.artifacts\release-bin-slice25\`: Release build succeeds with 0 warnings and full Release suite passes 307/307 tests.
- Geofence migration metadata was fixed so `scripts/ef.ps1 migrations list` discovers `AddGeofences` and `AddGeofenceEvents`; local PostgreSQL has both migrations applied.
- Slice 26 geofence management UI is implemented.
- Protected `/geofences` renders circular geofence create/edit controls, vehicle-group assignment checkboxes, geofence list rows with group summaries, and active/inactive status actions.
- Slice 26 focused E2E verification passes with `.artifacts\debug-bin-slice26-e2e\`: 110/110 tests passing.
- Slice 26 final verification passes with `.artifacts\release-bin-slice26\`: Release build succeeds with 0 warnings and full Release suite passes 310/310 tests.
- Slice 27 live-map circular geofence rendering is implemented.
- Protected `/live` loads active circular geofences, shows a geofence overlay toggle, filters overlays by selected vehicle group, and passes geofence state to `LiveMap`.
- `LiveMap.razor.js` renders geofences as MapLibre polygon fills/outlines with labels and popups.
- Slice 27 focused E2E verification passes with `.artifacts\debug-bin-slice27-e2e\`: 110/110 tests passing.
- Slice 27 final verification passes with `.artifacts\release-bin-slice27\`: Release build succeeds with 0 warnings and full Release suite passes 310/310 tests.
- Slice 28 map-based circle geofence drawing/editing is implemented.
- Protected `/geofences` includes a dedicated `GeofenceEditorMap` that lets users click the map to set center latitude/longitude, keeps numeric center/radius fields authoritative, and renders existing circular geofences as context.
- Slice 28 focused E2E verification passes with `.artifacts\debug-bin-slice28-e2e\`: 110/110 tests passing.
- Slice 28 final verification passes with `.artifacts\release-bin-slice28\`: Release build succeeds with 0 warnings and full Release suite passes 310/310 tests.
- Slice 28 runtime smoke confirms signed-in `/geofences` returns `200`, editor map markup is present, and `GeofenceEditorMap.razor.js` is served.
- Slice 29 polygon geofence backend foundation is implemented.
- Geofence domain now supports circle and polygon shapes; polygon vertices are validated for count, coordinates, duplicate consecutive points, and self-intersection.
- EF persistence includes nullable circle geometry columns and `fleety.geofence_polygon_vertices` with cascade delete.
- Authenticated polygon endpoints are available at `POST /api/geofences/polygon` and `PATCH /api/geofences/{geofenceId}/polygon`.
- Geofence processing evaluates active group-assigned polygons with ray-casting containment and emits the same entered/exited event rows as circle geofences.
- Slice 29 focused verification passes with `.artifacts\debug-bin-slice29-*`: Domain 79/79, Application 75/75, Infrastructure 34/34, Processing 24/24, and E2E 113/113.
- Slice 29 Release verification passes with `.artifacts\release-bin-slice29\`: Release build succeeds with 0 warnings; Domain 79/79, Application 75/75, Infrastructure 34/34, Processing 24/24, Ingestion 5/5, and E2E 113/113 test projects pass individually. The solution-level Release test wrapper timed out before reporting in this environment.
- Slice 30 polygon geofence UI and map rendering is implemented.
- Protected `/geofences` now supports Circle/Polygon shape selection, polygon vertex creation by map click, polygon vertex removal/clear controls, polygon create/update through `GeofenceService`, and circle create/edit compatibility.
- `GeofenceEditorMap.razor.js` renders draft and context polygons alongside circle geofences.
- `/live` renders active polygon geofence overlays, labels, and popups from stored ordered vertices alongside circular overlays.
- Slice 30 verification passes with `.artifacts\debug-bin-slice30-e2e\` and `.artifacts\release-bin-slice30\`: focused E2E 113/113, Release build 0 warnings, and full Release suite Domain 79/79, Application 75/75, Infrastructure 34/34, Processing 24/24, Ingestion 5/5, E2E 113/113.
- Slice 30 runtime smoke confirms both map JS modules are served and signed-in `/geofences` and `/live` return `200`.
- Slice 31 realtime geofence event publishing is implemented.
- `GeofenceProcessor.ApplyTelemetryAsync` returns the entered/exited events it persisted, and HTTP telemetry ingestion publishes those events through `IGeofenceEventPublisher` after geofence processing succeeds.
- `SignalRGeofenceEventPublisher` sends `GeofenceEventOccurred` on `/hubs/live-tracking` to organization, vehicle group, and vehicle groups with vehicle/geofence context.
- The `/live` browser SignalR client receives both `VehicleStateUpdated` and `GeofenceEventOccurred`; `/live` renders a bounded recent geofence event feed and includes active circle and polygon geofence overlays.
- Slice 31 verification passes with `.artifacts\debug-bin-slice31-processing\`, `.artifacts\debug-bin-slice31-e2e\`, and `.artifacts\release-bin-slice31\`: Processing 24/24, E2E 115/115, Release build 0 warnings, and full Release suite 332/332.
- Slice 31 runtime smoke confirms PostgreSQL migrations are up to date, `/dev/bootstrap` returns `200`, signed-in `/live` returns `200`, the geofence event feed markup is present, and `LiveTracking.razor.js` serves the `GeofenceEventOccurred` handler.
- Slice 32 geofence alert workflow foundation is implemented.
- `AddAlerts` migration adds `fleety.alerts` with source event idempotency, organization/vehicle/vehicle-group context, status lifecycle fields, optional geofence and telemetry source IDs, timestamp, and coordinates.
- Accepted telemetry creates open geofence alerts from persisted entered/exited geofence events after geofence processing succeeds; duplicate source event IDs are skipped.
- Authenticated `/api/alerts`, `/api/alerts/{alertId}/acknowledge`, and `/api/alerts/{alertId}/resolve` are available with organization and vehicle-group authorization.
- Protected `/alerts` UI lists and filters alerts and supports acknowledge/resolve actions.
- Slice 32 verification passes with `.artifacts\release-bin-slice32\`: Release build succeeds with 0 warnings and full Release suite passes 348/348 tests.
- Slice 32 runtime smoke confirms `AddAlerts` applies to local PostgreSQL, signed-in `/alerts` returns `200`, and the alert filter/empty-state markup renders.
- Slice 33 alert workflow hardening is implemented.
- Alert list filters and vehicle-group restricted reads now use the alert's stored vehicle-group context, so historical alerts remain authorized by event-time group even if the vehicle later moves groups.
- Invalid alert lifecycle transitions return controlled application errors; acknowledging a resolved alert maps to HTTP `409 Conflict`.
- Repeated no-op acknowledge/resolve actions return the current alert state without writing extra audit records.
- Slice 33 verification passes with `.artifacts\release-bin-slice33\`: Release build succeeds with 0 warnings and full Release suite passes 353/353 tests.
- Slice 34 alert rule management foundation is implemented.
- `AddAlertRules` migration adds `fleety.alert_rules` and `fleety.alert_rule_vehicle_group_assignments`.
- Authenticated `/api/alert-rules` list/create/detail/update/status endpoints manage geofence event rules with severity, geofence event mode, suppression window, status, and vehicle-group scope.
- Slice 34 verification passes with `.artifacts\release-bin-slice34\`: Release build succeeds with 0 warnings and full Release suite passes 371/371 tests.
- Slice 35 alert rule evaluation and suppression is implemented.
- `AddAlertRuleLinks` migration adds nullable `AlertRuleId` to `fleety.alerts` with a suppression-query index.
- Accepted telemetry creates geofence alerts only for active matching geofence event rules assigned to the vehicle's group; created alerts store the matching rule ID and use the rule severity.
- Suppression windows skip duplicate active alerts for the same rule, vehicle, geofence, source type, and event-time window. Resolved alerts do not suppress later alerts.
- Slice 35 verification passes with `.artifacts\release-bin-slice35\`: Release build succeeds with 0 warnings and full Release suite passes 378/378 tests.
- Slice 36 geofence boundary debounce is implemented.
- `AddGeofenceVehicleStateDebounce` migration adds nullable pending transition fields to `fleety.geofence_vehicle_states`.
- `GeofenceProcessor` keeps stable inside/outside state separate from pending transition candidates and confirms geofence events after the configured debounce window.
- The default geofence transition debounce window is 60 seconds; tests can set it to 0 seconds to preserve immediate transition behavior.
- Slice 36 verification passes with `.artifacts\release-bin-slice36\`: Release build succeeds with 0 warnings and full Release suite passes 389/389 tests.
- Slice 37 trip recalculation replay is implemented.
- `POST /api/trips/{tripId}/recalculate` now keeps the existing organization and vehicle-group authorization, writes `Trip.RecalculationRequested`, reloads telemetry for the stored trip time window, rebuilds route points/distance/timing on the existing trip, and returns the updated trip detail.
- Recalculation does not split, merge, or create trips; it replays telemetry inside the current persisted trip window only.
- Slice 37 verification passes with `dotnet test Fleety.slnx`: full Debug suite passes 394/394 tests.
- Slice 38 overspeed alert rules are implemented.
- Alert rules now support `Overspeed` with a required `SpeedThresholdKph`; accepted telemetry evaluates active overspeed rules assigned to the vehicle's group and creates a telemetry-sourced alert when speed exceeds the threshold.
- Overspeed alerts reuse existing alert severity, suppression, list, acknowledge, and resolve behavior. Alert rule management remains API-only; there is no dedicated alert rule UI page yet.
- Slice 38 verification passes with `dotnet test Fleety.slnx`: full Debug suite passes 408/408 tests. EF migration discovery lists `20260716201011_AddOverspeedAlertRules` as pending.
- Slice 39 alert rule management UI is implemented.
- Protected `/alert-rules` lists non-archived alert rules, supports geofence event and overspeed create/edit forms, vehicle-group assignment, and active/inactive/archive status actions through `AlertRuleService`.
- Slice 39 verification passes: focused UI `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter RegistryPagesTests` passes 28/28, isolated alert action endpoint verification passes after replacing the real audit writer with `NullAuditWriter` in the test host, and full `dotnet test Fleety.slnx` passes 411/411 tests.
- Slice 40 idle alert rules are implemented.
- Latest vehicle state now tracks `StatusChangedAt`; accepted telemetry evaluates active idle rules after latest-state projection and creates `TelemetryIdle` alerts when a vehicle remains in derived `Idle` state beyond the configured threshold.
- Alert rules now support nullable `IdleThresholdSeconds`, `/alert-rules` supports Idle mode, and `/alerts` can filter idle-sourced alerts.
- Slice 40 verification passes: `dotnet build Fleety.slnx --no-restore` succeeds with 0 warnings and `dotnet test Fleety.slnx --no-build` passes 426/426 tests.
- Slice 41 offline alert rules are implemented.
- Alert rules now support `Offline` with nullable persisted `OfflineThresholdSeconds`; `/alert-rules` supports Offline mode and `/alerts` can filter `TelemetryOffline` alerts.
- Latest vehicle state offline evaluation now invokes `OfflineAlertCreator`; matching active offline rules create rule-linked telemetry-sourced alerts using the last telemetry record as the idempotent source event.
- Slice 42 alert assignment and notes foundation is implemented.
- `AddAlertAssignmentAndNotes` migration adds nullable alert assignee fields and durable `fleety.alert_notes`.
- Authenticated alert actions now support assign-to-me, unassign, and add-note endpoints; `/alerts` shows assignment and note context plus matching controls.
- Slice 43 manual alert escalation foundation is implemented.
- `AddAlertEscalation` migration adds `EscalationLevel`, `EscalatedAt`, and `EscalatedByUserId` to alerts.
- Authenticated `/api/alerts/{alertId}/escalate` records one manual escalation for unresolved alerts; `/alerts` shows escalation state and an Escalate action.
- Slice 44 selected alert assignment is implemented.
- Authenticated `/api/alerts/{alertId}/assign` assigns an alert to a selected active user in the current organization; `/alerts` includes an assignee picker and displays assignee names when available.
- Slice 45 in-app alert notifications are implemented.
- `AddAlertNotifications` migration adds `fleety.alert_notifications`; alert creators write unread in-app notification records for newly created unsuppressed alerts. Authenticated notification list and mark-read APIs exist, and `/alerts` shows a compact notification list.
- Slice 46 user, organization, role, permission, and password management is implemented.
- Organization administrators can manage users at `/users`, including create, edit display name, activate/deactivate, change roles, set selected vehicle-group access for non-admins, and reset temporary passwords.
- Signed-in users can change their own password at `/account`; administrators can edit organization name/default timezone at `/organization`.
- User-management APIs exist under `/api/users`, `/api/roles`, `/api/account/change-password`, and `/api/organization`; inactive users are signed out on authenticated requests.
- Slice 47 dashboard summary foundation is implemented.
- Authenticated `GET /api/dashboard/summary` returns organization-scoped and vehicle-group-authorized fleet/trip/alert/status metrics with drill-through links. Maintenance values are placeholders until later Phase 5 slices.
- Slice 48 dashboard UI and drill-through is implemented.
- Protected `/dashboard` loads `DashboardSummaryService`, supports vehicle group/date filters, renders dashboard metric cards, fleet status counts, trip/alert/maintenance summary panels, and uses service-provided links to source pages.
- Slice 48 verification passes: `dotnet build Fleety.slnx --no-restore` succeeds with 0 warnings, focused `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter RegistryPagesTests` passes 32/32, and full `dotnet test Fleety.slnx --no-build` passes 479/479 tests.
- Local PostgreSQL can be started with `docker compose up -d postgres`.
- Smoke tests exist for every module.
- Fleet feature behavior includes vehicle groups, vehicles, drivers, tracking devices, and assignment history.

## Next Implementation Focus

Phase 5 should continue with maintenance workflows:

1. Slice 49: maintenance domain and plan APIs.
2. Slice 50: maintenance records and completion.
3. Slice 51: maintenance UI.

## Phase 1 Non-Goals

- MQTT ingestion.
- Trip detection.
- Geofences.
- Alerts.
- Full dashboard.
- Maintenance workflows.
- TimescaleDB, Redis, Orleans, or message broker infrastructure.

## Commands

```powershell
dotnet restore Fleety.slnx
dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-phase01-final\
dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-phase01-final\
dotnet run --project src/Fleety.Web/Fleety.Web.csproj --urls http://127.0.0.1:5128
docker compose up -d postgres
.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj
```
