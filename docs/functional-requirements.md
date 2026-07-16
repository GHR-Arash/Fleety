# Functional Requirements

## Phase 1: Fleet Visibility MVP

- Manage organizations, users, roles, and vehicle-group access.
- Register, edit, archive, and list vehicles.
- Create driver profiles and manage driver status.
- Register tracking devices and assign each active device to one vehicle.
- Assign drivers to vehicles and preserve assignment history.
- Accept authenticated HTTP telemetry from devices.
- Validate telemetry and enforce idempotency.
- Persist normalized telemetry.
- Calculate latest vehicle state.
- Display moving, stopped, idle, offline, and unknown statuses.
- Push latest state updates to live tracking clients through SignalR.
- Show authorized vehicles on a live map.
- Support search and filters for vehicle, driver, plate number, device ID, status, and group.
- Show selected vehicle details and recent trail.
- Audit administrative changes.

## Phase 2: Trips and Historical Activity

- Detect trip starts and ends from telemetry.
- Store route points for trips.
- List trips by vehicle, driver, group, and date range.
- Show trip detail route and summary metrics.
- Recalculate trips with audit history.
- Export trips and vehicle activity to CSV.

## Phase 3: Geofences and Operational Events

- Create and manage circular geofences.
- Assign geofences to vehicle groups.
- Display geofences on the live map.
- Detect geofence entry and exit.
- Store event history.
- Suppress duplicate boundary events caused by GPS noise.
- Export geofence events to CSV.

## Phase 4: Alerts and Exception Workflow

- Configure alert rules for overspeed, idle, offline, and geofence events.
- Suppress duplicate alerts within configurable windows.
- List and filter alerts.
- Acknowledge, assign, note, and resolve alerts.
- Show source rule, event, telemetry, vehicle, driver, timestamp, and location.

## Phase 5: Dashboard, Reports, and Maintenance Basics

- Show dashboard metrics for fleet status, active trips, alerts, distance, idle time, maintenance, utilization, and driver activity.
- Link dashboard metrics to source details.
- Define maintenance plans by date, odometer, and engine hours.
- Record scheduled and completed maintenance.
- Mark vehicles unavailable during maintenance.
- Export MVP reports to CSV.

## Phase 6: Hardening and Release Readiness

- Measure telemetry-to-map latency.
- Validate live map behavior with at least 1,000 visible vehicles.
- Add ingestion rate limiting.
- Add processing failure visibility and retry path.
- Add health checks and observability dashboards.
- Complete security and authorization review.
