# Fleety Roadmap and Delivery Phases

## Roadmap Strategy

Build Fleety as a sequence of vertical product slices. Each phase must leave the system demonstrably usable, with server-side authorization, tests, and a working UI path for the primary user flow in that phase.

The roadmap prioritizes live operational visibility first, then adds historical intelligence, exception management, reporting, and later optimization.

## Phase 0: Product and Architecture Foundation

Goal: create the project foundation and lock the first implementation choices.

Scope:

- Confirm frontend stack: Blazor and Razor Pages.
- Confirm first map provider.
- Confirm authentication approach.
- Confirm PostgreSQL-only telemetry storage for the first slice or TimescaleDB from day one.
- Create .NET solution and project structure.
- Add baseline architecture documents.
- Add test projects and canonical build/test commands.
- Define organization isolation and authorization conventions.

Exit criteria:

- `Fleety.slnx` builds.
- Test projects run, even if only smoke tests exist.
- Architecture context and product decisions are documented.
- First implementation slice is approved.

## Phase 1: Fleet Visibility MVP

Goal: prove the core Fleety loop: register assets, ingest telemetry, calculate latest state, and show vehicles live on a map.

Primary users:

- Dispatcher.
- Fleet Manager.
- Organization Administrator.
- Tracking Device or integration.

Scope:

- Organization, user, role, and vehicle-group foundation.
- Vehicle registration, edit, archive, and list.
- Driver profile basics.
- Tracking device registration and device-to-vehicle assignment.
- HTTP telemetry ingestion.
- Telemetry validation, idempotency, and normalized storage.
- Latest vehicle state projection.
- Moving, stopped, idle, offline, and unknown status calculation.
- SignalR live tracking hub.
- Live tracking page with map, markers, status styling, search, filters, detail panel, and recent trail.
- Basic audit logging for administrative changes.

Deferred from this phase:

- MQTT ingestion.
- Trip detection.
- Geofences.
- Alerts.
- Dashboard metrics beyond minimal fleet counts.
- CSV exports.

Exit criteria:

- A device can submit telemetry through HTTP.
- A vehicle's latest state updates from accepted telemetry.
- A dispatcher sees authorized vehicles on the live map without manual refresh.
- Search and filters work for vehicle, driver, plate number, device ID, and status.
- Unauthorized organization or vehicle-group data is not visible through API, UI, or SignalR.
- Duplicate telemetry does not create duplicate processing effects.

## Phase 2: Trips and Historical Activity

Goal: turn live telemetry into inspectable trip history.

Primary users:

- Fleet Manager.
- Dispatcher.

Scope:

- Trip start/end detection.
- Trip route storage and query APIs.
- Trip list filtered by vehicle, driver, group, and date range.
- Trip detail page with route map, duration, distance, speed, idle time, start/end points, vehicle, and driver.
- Temporary GPS gap handling.
- Trip recalculation command with audit history.
- CSV export for trips and vehicle activity.

Exit criteria:

- Trips are generated from incoming telemetry.
- A fleet manager can review a completed trip route.
- Temporary GPS gaps do not automatically split a trip.
- Recalculated trips retain an audit trail.
- Trip APIs and exports enforce organization and vehicle-group permissions.

## Phase 3: Geofences and Operational Events

Goal: detect important operational events from telemetry.

Primary users:

- Dispatcher.
- Fleet Manager.

Scope:

- Circular geofence CRUD.
- Assign geofences to vehicle groups.
- Display geofences on the live map.
- Geofence entry and exit event generation.
- Event history list and filters.
- Event model for status changes, trip start/end, geofence crossings, overspeed, idle, offline, invalid telemetry, and low battery.
- GPS boundary noise suppression for geofence events.
- CSV export for geofence events.

Deferred from this phase:

- Polygon geofence editing.
- Complex active schedules beyond MVP schedule rules.

Exit criteria:

- A vehicle crossing a circular geofence boundary creates exactly one entry or exit event per crossing.
- Geofence events include vehicle, location, timestamp, telemetry source, and geofence.
- GPS noise near a boundary does not create excessive duplicate events.
- Users only see events for vehicles they can access.

## Phase 4: Alerts and Exception Workflow

Goal: make operational exceptions actionable.

Primary users:

- Dispatcher.
- Fleet Manager.
- Maintenance Manager.

Scope:

- Alert rule CRUD for overspeed, excessive idle, offline vehicle, and geofence entry/exit.
- Alert suppression windows.
- In-app alert list and detail.
- Acknowledge, assign, note, and resolve workflows.
- Alert status history.
- Basic notification delivery abstraction for in-app notifications.
- Delivery failure recording and retry state.
- CSV export for alerts and overspeed/offline reports.

Deferred from this phase:

- Email, SMS, push, and webhook delivery unless specifically approved.
- Escalation workflow beyond status and assignment.

Exit criteria:

- Events create alerts according to configured rules.
- Duplicate alerts are suppressed within the configured window.
- Dispatchers can acknowledge, assign, note, and resolve alerts.
- Alert details show source rule, source event, source telemetry, vehicle, driver, timestamp, and location.
- Alert APIs and UI respect organization and vehicle-group permissions.

## Phase 5: Dashboard, Reports, and Maintenance Basics

Goal: provide operational summaries and basic maintenance visibility.

Primary users:

- Fleet Manager.
- Maintenance Manager.
- Organization Administrator.

Scope:

- Dashboard summary metrics.
- Drill-through links from metrics to vehicles, trips, alerts, and maintenance.
- Maintenance plans based on date, odometer, and engine hours.
- Maintenance records for scheduled and completed service.
- Vehicle unavailable state during maintenance.
- Maintenance due indicators in dispatch and dashboard views.
- CSV exports for idle time, offline devices, driver activity, maintenance due, and maintenance cost.
- Organization-level report timezone behavior.

Exit criteria:

- Dashboard metrics match detailed source data.
- Metrics and reports enforce permissions.
- Maintenance due state updates from odometer and engine-hour telemetry.
- Completed maintenance advances the relevant interval.
- Vehicles under maintenance are identifiable in dispatch views.

## Phase 6: Hardening and Release Readiness

Goal: prepare the MVP for real pilot usage.

Status: compressed alpha-readiness pass complete for `v0.1.0-alpha.2` candidacy. Durable retry, distributed observability dashboards, backup/restore automation, retention workers, and security-header/CSP hardening are deferred beyond alpha.2.

Scope:

- Performance testing for live map with at least 1,000 visible vehicles.
- Telemetry-to-map latency measurement.
- Ingestion rate limits.
- Processing retry and failure visibility.
- Audit log review coverage.
- Retention policy implementation for telemetry and audit logs.
- Observability dashboards and health checks.
- Backup and restore runbook.
- Security review for authentication, device credentials, authorization, and exports.
- End-to-end test coverage for primary user flows.

Exit criteria:

- Median telemetry-to-map latency is measured and normally under five seconds.
- Common vehicle and trip queries return within two seconds under expected MVP load.
- All MVP acceptance scenarios pass.
- Operational dashboards expose ingestion, processing, live clients, offline devices, alerts, and database health.
- Release checklist is complete.

## Post-MVP Roadmap

### Phase 7: Fleet Operations

- Work orders.
- Dispatch jobs.
- Driver mobile application.
- Route planning.
- Estimated arrival times.
- Customer tracking links.

### Phase 8: Fleet Optimization

- Driver behavior scoring.
- Fuel analysis.
- Maintenance cost optimization.
- Cost per vehicle.
- Utilization analysis.
- Predictive maintenance.
- Anomaly detection.
- Route optimization.

### Phase 9: Enterprise Scale and Integrations

- MQTT at scale if not already delivered.
- Third-party telematics provider adapters.
- Webhook delivery for alerts.
- Scheduled report delivery.
- Advanced organization policy controls.
- Optional Redis, TimescaleDB optimization, message broker, or Orleans based on measured need.

## Cross-Phase Gates

Every implementation phase must satisfy:

- Build succeeds.
- Relevant automated tests pass.
- Organization isolation is tested.
- Vehicle-group authorization is tested for new data surfaces.
- Audit logging exists for administrative and security-sensitive changes.
- Documentation is updated when architecture, commands, or scope changes.
- No deferred feature is pulled into scope without updating the spec.

## Phase Dependencies

```text
Phase 0: Foundation
  -> Phase 1: Fleet Visibility MVP
      -> Phase 2: Trips and Historical Activity
          -> Phase 3: Geofences and Operational Events
              -> Phase 4: Alerts and Exception Workflow
                  -> Phase 5: Dashboard, Reports, and Maintenance Basics
                      -> Phase 6: Hardening and Release Readiness
                          -> Phase 7+: Post-MVP Expansion
```

## Parallelization

Safe to parallelize after Phase 0:

- UI shell and domain model tests once route/API contracts are stable.
- Vehicle management and driver management after organization authorization is defined.
- Reporting exports after source queries are implemented.
- Documentation and acceptance test authoring.

Must stay sequential:

- Organization isolation before tenant-owned feature APIs.
- Device registration before accepted telemetry processing.
- Telemetry persistence before latest state projection.
- Latest state projection before live tracking.
- Event generation before alert rules.
- Trip route persistence before trip detail UI.

Needs coordination:

- API DTOs shared by UI and tests.
- Map provider integration.
- Timezone and retention behavior.
- Telemetry storage strategy.
