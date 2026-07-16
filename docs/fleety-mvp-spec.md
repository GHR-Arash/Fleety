# Spec: Fleety MVP Fleet Management Platform

## Assumptions

1. Fleety is a web-based SaaS fleet management platform, not a native mobile-first product.
2. The MVP is a modular .NET application, initially deployed as a modular monolith rather than microservices.
3. ASP.NET Core hosts APIs, background workers, real-time delivery, and the first operational web UI.
4. PostgreSQL stores transactional data; telemetry can start in PostgreSQL and move to TimescaleDB when volume requires it.
5. SignalR is used for live vehicle state updates to browser clients.
6. Initial telemetry ingestion supports HTTP first; MQTT is part of MVP scope but can be delivered after HTTP ingestion if needed.
7. Authentication is organization-user based with server-enforced role and vehicle-group authorization.
8. The MVP optimizes for operational visibility before optimization, maintenance cost analysis, dispatch jobs, or driver mobile workflows.

Correct these before implementation planning if any are wrong.

## Objective

Build the first releasable version of Fleety: a multi-organization fleet management platform centered on live vehicle visibility.

The MVP must let fleet operators register vehicles, drivers, and tracking devices; ingest normalized telemetry; calculate latest vehicle state; display authorized vehicles on a live map; detect trips, geofence crossings, and common alerts; and provide basic dashboards, CSV exports, and audit logging.

Primary users:

- Fleet Manager: monitors fleet performance, reviews trips, configures operational rules, and accesses reports.
- Dispatcher: tracks vehicles live, searches/filter vehicles, investigates alerts, and assigns drivers.
- Maintenance Manager: sees vehicles requiring maintenance and unavailable vehicles.
- Organization Administrator: manages users, roles, devices, groups, and organization settings.
- Driver: appears as an operational entity in MVP; driver self-service UI is excluded.
- Tracking Device or integration: submits GPS and telemetry data.

MVP success means a dispatcher can open Fleety, identify every authorized vehicle's current status, find a specific vehicle or driver, inspect stale/offline data, view trips and geofence events, and resolve common alerts without manual page refreshes.

## Tech Stack

- Language: C# with .NET 8 or later.
- Backend: ASP.NET Core Web API.
- Web UI: Blazor and Razor Pages.
- Realtime: ASP.NET Core SignalR.
- Database: PostgreSQL.
- Time-series option: TimescaleDB extension or later dedicated time-series storage.
- ORM/data access: Entity Framework Core for transactional data; raw SQL or specialized queries for telemetry-heavy reads when needed.
- Background processing: ASP.NET Core hosted services for MVP; queue-backed workers may be introduced when ingestion reliability requires it.
- Message broker: optional for MVP; do not add until ingestion retry and throughput needs justify it.
- Object storage: deferred unless document upload is included in the first build slice.
- Observability: OpenTelemetry-compatible logging, metrics, and tracing.
- Tests: xUnit or NUnit for .NET tests; Playwright for end-to-end browser tests when UI exists.

## Commands

These are the intended canonical commands once the solution exists:

```powershell
dotnet restore Fleety.slnx
dotnet build Fleety.slnx --configuration Release --no-restore
dotnet test Fleety.slnx --configuration Release --no-build
dotnet run --project src/Fleety.Web/Fleety.Web.csproj --urls http://127.0.0.1:5128
dotnet ef database update --project src/Fleety.Infrastructure/Fleety.Infrastructure.csproj --startup-project src/Fleety.Web/Fleety.Web.csproj
```

If the frontend is split into a separate JavaScript app, add exact package-manager commands to this spec before implementing UI work.

## Project Structure

Target structure:

```text
src/
  Fleety.Domain/              Core domain entities, value objects, rules, domain events
  Fleety.Application/         Use cases, commands, queries, validation, authorization policies
  Fleety.Infrastructure/      EF Core, PostgreSQL, telemetry persistence, external integrations
  Fleety.Ingestion/           Device adapters, HTTP/MQTT ingestion endpoints, normalization
  Fleety.Processing/          Vehicle state, trip detection, geofence evaluation, alert evaluation
  Fleety.Web/                 API host, SignalR hubs, UI host, authentication, composition root
tests/
  Fleety.Domain.Tests/        Pure domain rule tests
  Fleety.Application.Tests/   Use case and authorization tests
  Fleety.Infrastructure.Tests/Database and persistence tests
  Fleety.Ingestion.Tests/     Telemetry contract, validation, idempotency tests
  Fleety.Processing.Tests/    State, trip, geofence, and alert processing tests
  Fleety.E2E.Tests/           Browser/API workflow tests
docs/
  fleety-mvp-spec.md          This implementation specification
  architecture-context.md     Compact architecture state
  functional-requirements.md  Detailed functional requirements by module
  product-decisions.md        Accepted decisions and rejected alternatives
tasks/
  slice-01-plan.md            Implementation plan for first slice
  slice-01-todo.md            Task checklist for first slice
```

## Code Style

Use explicit domain language and keep raw device protocol concerns outside the core domain. Prefer small immutable value objects for concepts with validation rules.

Example style:

```csharp
public sealed record TelemetryPoint(
    Guid OrganizationId,
    Guid DeviceId,
    Instant DeviceTimestamp,
    Instant ReceivedAt,
    GeoCoordinate Coordinate,
    decimal? SpeedKph,
    decimal? HeadingDegrees,
    bool? IgnitionOn,
    long? OdometerMeters,
    long? EngineHoursSeconds);

public sealed class VehicleStateCalculator
{
    public VehicleState Calculate(
        Vehicle vehicle,
        TelemetryPoint latestTelemetry,
        VehicleStatusSettings settings,
        Instant now)
    {
        if (now - latestTelemetry.DeviceTimestamp > settings.OfflineTimeout)
        {
            return VehicleState.Offline(vehicle.Id, latestTelemetry.DeviceTimestamp);
        }

        if (latestTelemetry.IgnitionOn == true &&
            latestTelemetry.SpeedKph.GetValueOrDefault() > settings.MovingSpeedThresholdKph)
        {
            return VehicleState.Moving(vehicle.Id, latestTelemetry.DeviceTimestamp);
        }

        return latestTelemetry.IgnitionOn == true
            ? VehicleState.IdleOrStopped(vehicle.Id, latestTelemetry.DeviceTimestamp)
            : VehicleState.Stopped(vehicle.Id, latestTelemetry.DeviceTimestamp);
    }
}
```

Conventions:

- Use organization-scoped identifiers on every tenant-owned aggregate and query.
- Name use cases by intent, such as `AssignDriverToVehicle`, `RegisterTrackingDevice`, and `AcknowledgeAlert`.
- Keep API request/response DTOs separate from domain entities.
- Store both device timestamp and server receipt timestamp for telemetry.
- Prefer deterministic rules before machine-learning or heuristic features.
- Use UTC timestamps only in storage and APIs.
- Validate all external input before it reaches domain logic.

## Functional Scope

### Included in MVP

- Organization and user management.
- Role-based access control.
- Vehicle groups and group-scoped visibility.
- Vehicle registration, editing, archival, and tracking device assignment.
- Driver profiles, driver status, and driver-to-vehicle assignment history.
- Tracking device registration and authentication.
- HTTP telemetry ingestion.
- MQTT telemetry ingestion if the first ingestion slice remains on schedule.
- Normalized telemetry model.
- Latest vehicle state projection.
- Live map with realtime updates.
- Moving, stopped, idle, offline, and unknown vehicle statuses.
- Vehicle search and filtering.
- Recent movement trail for a selected vehicle.
- Automatic trip detection.
- Trip history and route display.
- Circular geofences.
- Geofence entry and exit events.
- Overspeed, excessive idle, and offline alerts.
- In-app alert list, acknowledge, assign, note, and resolve.
- Basic dashboard metrics.
- CSV export for trips, vehicle activity, alerts, and geofence events.
- Audit logging for administrative and security-sensitive actions.

### Excluded from MVP

- Route optimization.
- Job dispatch workflow.
- Native or mobile driver application.
- Fuel card integration.
- Advanced CAN bus diagnostics.
- Camera/video telematics.
- Predictive maintenance.
- Driver behavior scoring.
- Electronic proof of delivery.
- Billing and subscription management.
- Complex polygon geofence editing.
- AI-based recommendations.
- Scheduled recurring report delivery.

## Domain Model

### Organization

Represents a fleet-owning customer. All tenant-owned data belongs to exactly one organization.

Required fields:

- `Id`
- `Name`
- `Status`
- `DefaultTimezone`
- `CreatedAt`
- `UpdatedAt`

### User

Represents a person who can access Fleety.

Required fields:

- `Id`
- `OrganizationId`
- `Email`
- `DisplayName`
- `Status`
- `Roles`
- `AllowedVehicleGroupIds`
- `CreatedAt`
- `LastLoginAt`

### Vehicle

Represents a physical fleet asset.

Required fields:

- `Id`
- `OrganizationId`
- `VehicleGroupId`
- `PlateNumber`
- `Vin`
- `Manufacturer`
- `Model`
- `ProductionYear`
- `VehicleType`
- `FuelType`
- `OdometerMeters`
- `EngineHoursSeconds`
- `Capacity`
- `OperationalStatus`
- `ArchivedAt`

Rules:

- Plate number must be unique within an organization unless archived duplicate handling is explicitly approved.
- Archived vehicles are hidden from active fleet views.
- Historical telemetry, trips, events, and alerts remain available after archival.

### Driver

Represents a person who operates vehicles.

Required fields:

- `Id`
- `OrganizationId`
- `DisplayName`
- `PhoneNumber`
- `Email`
- `LicenseNumber`
- `LicenseExpiresAt`
- `Status`
- `CreatedAt`
- `ArchivedAt`

Rules:

- Suspended and expired-license drivers cannot receive new assignments unless an administrator override is explicitly supported.
- A driver may have only one active vehicle assignment by default.

### TrackingDevice

Represents a physical device, mobile app, or integration identity that sends telemetry.

Required fields:

- `Id`
- `OrganizationId`
- `ExternalDeviceId`
- `Protocol`
- `SecretHash`
- `Status`
- `AssignedVehicleId`
- `LastSeenAt`

Rules:

- An active device can be assigned to only one active vehicle.
- Device authentication is independent from user authentication.
- Inactive devices cannot create accepted telemetry records.

### TelemetryRecord

Represents normalized telemetry at one point in time.

Required fields:

- `Id`
- `OrganizationId`
- `VehicleId`
- `DeviceId`
- `IdempotencyKey`
- `DeviceTimestamp`
- `ReceivedAt`
- `Latitude`
- `Longitude`
- `AccuracyMeters`
- `SpeedKph`
- `HeadingDegrees`
- `AltitudeMeters`
- `IgnitionOn`
- `OdometerMeters`
- `EngineHoursSeconds`
- `RawPayloadRef`
- `ValidationStatus`

Rules:

- The system must distinguish `DeviceTimestamp` from `ReceivedAt`.
- Duplicate telemetry with the same device and idempotency key must not be processed twice.
- Out-of-order telemetry may be stored but must not incorrectly regress the latest vehicle state.
- Invalid telemetry is isolated with a reason and does not update vehicle state.

### VehicleState

Latest operational state projection for one vehicle.

Required fields:

- `OrganizationId`
- `VehicleId`
- `TelemetryRecordId`
- `Status`
- `Latitude`
- `Longitude`
- `SpeedKph`
- `HeadingDegrees`
- `IgnitionOn`
- `DeviceTimestamp`
- `ReceivedAt`
- `UpdatedAt`
- `IsStale`

Status rules:

- Moving: ignition is on and speed exceeds configured threshold.
- Idle: ignition is on and vehicle remains stationary beyond configured duration.
- Stopped: ignition is off and the vehicle is not moving.
- Offline: no accepted telemetry has arrived within configured timeout.
- Unknown: telemetry is insufficient to determine state.

### DriverAssignment

Connects a driver to a vehicle for a time range.

Required fields:

- `Id`
- `OrganizationId`
- `VehicleId`
- `DriverId`
- `StartedAt`
- `EndedAt`
- `CreatedByUserId`

Rules:

- A vehicle can have only one active driver assignment.
- A driver can have only one active vehicle assignment unless organization settings allow otherwise.
- Assignment history must not be overwritten.

### Trip

Represents a meaningful period of vehicle movement.

Required fields:

- `Id`
- `OrganizationId`
- `VehicleId`
- `DriverId`
- `StartedAt`
- `EndedAt`
- `StartLatitude`
- `StartLongitude`
- `EndLatitude`
- `EndLongitude`
- `DistanceMeters`
- `MaxSpeedKph`
- `AverageSpeedKph`
- `IdleDurationSeconds`
- `Status`
- `Version`

Rules:

- Trip starts when ignition turns on or movement exceeds configured threshold.
- Trip ends when ignition turns off and the vehicle remains stationary for configured duration.
- Temporary GPS gaps do not automatically create duplicate trips.
- Recalculated trips keep audit history.

### Geofence

Represents a virtual geographic boundary.

MVP required fields:

- `Id`
- `OrganizationId`
- `Name`
- `Category`
- `ShapeType`
- `CenterLatitude`
- `CenterLongitude`
- `RadiusMeters`
- `ActiveSchedule`
- `AssignedVehicleGroupIds`
- `Status`

MVP supports circular geofences only. Polygon geofences are deferred.

### Event

Represents a detected operational occurrence.

Required fields:

- `Id`
- `OrganizationId`
- `VehicleId`
- `DriverId`
- `TelemetryRecordId`
- `Type`
- `OccurredAt`
- `Latitude`
- `Longitude`
- `Payload`

Event types:

- `VehicleStatusChanged`
- `TripStarted`
- `TripEnded`
- `GeofenceEntered`
- `GeofenceExited`
- `OverspeedDetected`
- `ExcessiveIdleDetected`
- `VehicleOfflineDetected`
- `TelemetryInvalid`
- `DeviceBatteryLow`

### AlertRule

Defines when an event becomes an alert.

Required fields:

- `Id`
- `OrganizationId`
- `Name`
- `Type`
- `VehicleGroupIds`
- `Thresholds`
- `Schedule`
- `SuppressionWindowSeconds`
- `DeliveryChannels`
- `Status`

### Alert

Represents an actionable operational exception.

Required fields:

- `Id`
- `OrganizationId`
- `VehicleId`
- `DriverId`
- `AlertRuleId`
- `SourceEventId`
- `Status`
- `Severity`
- `CreatedAt`
- `AcknowledgedAt`
- `AcknowledgedByUserId`
- `AssignedToUserId`
- `ResolvedAt`
- `ResolvedByUserId`
- `ResolutionNotes`

Rules:

- Duplicate active alerts are suppressed within the rule's configured window.
- Alert delivery failure is recorded and retryable.
- Users can distinguish active, acknowledged, assigned, and resolved alerts.

### MaintenancePlan and MaintenanceRecord

MVP supports basic due-state visibility. Full predictive maintenance is excluded.

Required fields:

- `MaintenancePlan`: organization, vehicle/group scope, interval type, interval value, warning threshold.
- `MaintenanceRecord`: vehicle, scheduled date, completed date, odometer, engine hours, provider, cost, notes.

Rules:

- Odometer and engine-hour due state updates when accepted telemetry changes.
- Completed maintenance advances the relevant service interval.
- Historical maintenance records cannot be silently deleted.

## Telemetry Ingestion Contract

### HTTP Endpoint

```http
POST /api/ingestion/http/telemetry
Authorization: DeviceKey {device-key}
Content-Type: application/json
Idempotency-Key: {stable-message-id}
```

Request body:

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
  "batteryPercent": 82,
  "sensors": {
    "doorOpen": false
  }
}
```

Responses:

- `202 Accepted`: telemetry accepted for processing.
- `400 Bad Request`: payload shape or value is invalid.
- `401 Unauthorized`: device credentials are missing or invalid.
- `403 Forbidden`: device is inactive or not allowed to submit.
- `409 Conflict`: duplicate idempotency key already processed or accepted.
- `422 Unprocessable Entity`: telemetry is structurally valid but unusable, such as impossible coordinates.
- `429 Too Many Requests`: device or organization exceeds ingestion rate limit.

### MQTT Topic

Proposed topic shape:

```text
fleety/{organizationId}/devices/{externalDeviceId}/telemetry
```

MQTT payload uses the same normalized fields as HTTP. Device authentication, topic authorization, and QoS policy must be specified before implementation.

### Validation Rules

- Latitude must be between -90 and 90.
- Longitude must be between -180 and 180.
- Speed cannot be negative.
- Heading must be 0 through 359.999 when present.
- Device timestamp cannot be unreasonably far in the future.
- Device timestamp older than the organization retention/import window is stored only through an explicit replay/import path.
- A device must be assigned to a vehicle before telemetry updates vehicle state.

## Processing Pipeline

For each accepted telemetry message:

1. Authenticate telemetry source.
2. Validate payload and normalize protocol-specific fields.
3. Resolve organization, device, and assigned vehicle.
4. Persist raw payload reference if raw retention is enabled.
5. Persist normalized telemetry with idempotency key.
6. Update latest vehicle state if the message is newer than the current state or is part of a controlled replay.
7. Publish `VehicleStateUpdated` to authorized real-time subscribers.
8. Evaluate trip detection.
9. Evaluate geofence crossings.
10. Evaluate status changes, overspeed, idle, and offline rules.
11. Create events.
12. Apply alert rules and suppression.
13. Update dashboard projections.
14. Record processing failures for retry or operator review.

Required characteristics:

- Processing must be idempotent.
- Delayed telemetry must not silently overwrite newer latest state.
- Invalid telemetry must be visible to administrators.
- Processing logic must support replay for telemetry recalculation.
- Processing delay must be measurable.

## API Surface

All APIs must enforce organization isolation on the server.

### Organization and Users

- `GET /api/me`
- `GET /api/organizations/current`
- `PATCH /api/organizations/current/settings`
- `GET /api/users`
- `POST /api/users/invitations`
- `PATCH /api/users/{userId}/roles`
- `PATCH /api/users/{userId}/status`

### Vehicles

- `GET /api/vehicles`
- `POST /api/vehicles`
- `GET /api/vehicles/{vehicleId}`
- `PATCH /api/vehicles/{vehicleId}`
- `POST /api/vehicles/{vehicleId}/archive`
- `POST /api/vehicles/{vehicleId}/device-assignment`
- `DELETE /api/vehicles/{vehicleId}/device-assignment`
- `GET /api/vehicles/{vehicleId}/state`
- `GET /api/vehicles/{vehicleId}/activity-summary`

### Drivers

- `GET /api/drivers`
- `POST /api/drivers`
- `GET /api/drivers/{driverId}`
- `PATCH /api/drivers/{driverId}`
- `PATCH /api/drivers/{driverId}/status`
- `POST /api/driver-assignments`
- `PATCH /api/driver-assignments/{assignmentId}/end`
- `GET /api/drivers/{driverId}/assignments`

### Live Tracking

- `GET /api/live/vehicles`
- `GET /api/live/vehicles/{vehicleId}`
- `GET /api/live/vehicles/{vehicleId}/trail?durationMinutes=30`
- `GET /api/live/search?query={query}`

SignalR hub:

- `/hubs/live-tracking`

Hub subscriptions:

- `SubscribeOrganizationFleet`
- `SubscribeVehicleGroup`
- `SubscribeVehicle`
- `Unsubscribe`

Hub messages:

- `VehicleStateUpdated`
- `VehicleStatusChanged`
- `AlertCreated`
- `TripStarted`
- `TripEnded`

### Trips

- `GET /api/trips`
- `GET /api/trips/{tripId}`
- `GET /api/trips/{tripId}/route`
- `POST /api/trips/{tripId}/recalculate`
- `GET /api/trips/export.csv`

### Geofences

- `GET /api/geofences`
- `POST /api/geofences`
- `GET /api/geofences/{geofenceId}`
- `PATCH /api/geofences/{geofenceId}`
- `PATCH /api/geofences/{geofenceId}/status`
- `GET /api/geofence-events`

### Alerts

- `GET /api/alert-rules`
- `POST /api/alert-rules`
- `PATCH /api/alert-rules/{alertRuleId}`
- `GET /api/alerts`
- `GET /api/alerts/{alertId}`
- `POST /api/alerts/{alertId}/acknowledge`
- `POST /api/alerts/{alertId}/assign`
- `POST /api/alerts/{alertId}/notes`
- `POST /api/alerts/{alertId}/resolve`

### Dashboard and Reports

- `GET /api/dashboard/summary`
- `GET /api/reports/vehicle-activity.csv`
- `GET /api/reports/trips.csv`
- `GET /api/reports/idle-time.csv`
- `GET /api/reports/overspeed.csv`
- `GET /api/reports/offline-devices.csv`
- `GET /api/reports/geofence-events.csv`

## UI Requirements

### Live Tracking Page

Required capabilities:

- Full-page interactive map as the primary surface.
- Vehicle markers with status-specific visual treatment.
- Clustered markers when zoomed out.
- Search by vehicle, driver, plate number, or device ID.
- Filters for moving, idle, stopped, offline, available, assigned, and vehicle group.
- Vehicle detail panel showing driver, speed, heading, ignition, current trip, today's distance, last telemetry timestamp, received timestamp, and device connectivity.
- Follow selected vehicle as it moves.
- Recent movement trail for selected vehicle.
- Link to vehicle history and current trip.
- Clear stale/offline indication.

Acceptance:

- Vehicle positions update without manual refresh.
- Timestamp shown is the telemetry timestamp.
- User can identify stale locations.
- User sees only authorized vehicles.

### Vehicle and Driver Management

Required capabilities:

- List, search, create, edit, archive vehicles.
- Assign vehicle group, tracking device, and current driver.
- List, search, create, edit, suspend drivers.
- View driver assignment history.

Acceptance:

- Device assignment uniqueness is enforced.
- Archived vehicles leave active fleet views but retain history.
- Driver assignment history records start and end times.

### Trip History

Required capabilities:

- List trips by vehicle, driver, group, and date range.
- Show route on map.
- Display duration, distance, maximum speed, average speed, idle duration, start/end location, driver, and vehicle.
- Export filtered trip history to CSV.

Acceptance:

- Trips are generated from telemetry.
- Temporary GPS gaps do not create duplicate trips.
- Recalculation is auditable.

### Alerts

Required capabilities:

- List active, acknowledged, assigned, and resolved alerts.
- Filter by type, severity, vehicle, group, and date.
- Acknowledge, assign, add notes, resolve.
- Show triggering event, source telemetry, location, and rule.

Acceptance:

- Duplicate alerts are suppressed by rule.
- Alert status transitions are recorded.
- Delivery failures are visible and retryable.

### Dashboard

Required metrics:

- Total vehicles.
- Moving vehicles.
- Idle vehicles.
- Stopped vehicles.
- Offline vehicles.
- Active trips.
- Alerts requiring attention.
- Distance traveled today.
- Total idle time.
- Vehicles requiring maintenance.
- Vehicle utilization.
- Driver activity.

Acceptance:

- Metrics respect permissions.
- Metrics link to underlying details.
- Values are derived from the same data used by detailed views.

## Authorization Model

Default roles:

- Organization Administrator.
- Fleet Manager.
- Dispatcher.
- Maintenance Manager.
- Driver.
- Read-Only Viewer.

Rules:

- Organization isolation is mandatory on all data reads and writes.
- Authorization is enforced server-side, never only in UI.
- Vehicle-group access limits live tracking, trip, alert, report, and export results.
- Administrative changes are audit logged.
- Device credentials cannot be used as user credentials.

## Testing Strategy

### Unit Tests

Use for:

- Vehicle status calculation.
- Telemetry validation.
- Trip start/end rules.
- Geofence entry/exit calculations.
- Alert suppression.
- Driver assignment constraints.
- Authorization policy decisions.

### Integration Tests

Use for:

- API endpoints with organization isolation.
- EF Core persistence constraints.
- Idempotent telemetry ingestion.
- Out-of-order telemetry handling.
- SignalR subscription authorization.
- CSV export filtering.

### End-to-End Tests

Use for:

- Dispatcher tracks a vehicle on the live map.
- Dispatcher searches and filters vehicles.
- Fleet manager reviews a trip route.
- Dispatcher acknowledges and resolves an alert.
- Admin assigns a device and driver to a vehicle.

### Acceptance Test Scenarios

1. Given a device posts valid telemetry for an assigned vehicle, when processing completes, then the live map updates within five seconds.
2. Given a user has access to only one vehicle group, when they open live tracking, then vehicles from other groups are absent from map, search, reports, and hub updates.
3. Given telemetry stops arriving beyond the offline timeout, when offline evaluation runs, then the vehicle is marked offline and an offline alert is created if a rule applies.
4. Given a duplicate telemetry message with the same idempotency key, when it is received again, then no duplicate telemetry, trip point, event, or alert is created.
5. Given temporary GPS gaps during a trip, when telemetry resumes, then the trip remains continuous unless configured end conditions are met.
6. Given a vehicle crosses a circular geofence boundary, when geofence evaluation runs, then exactly one entry or exit event is created for that crossing.
7. Given an active overspeed alert exists within the suppression window, when another overspeed event occurs, then a duplicate alert is not created.

## Non-Functional Requirements

### Performance

- Live vehicle updates normally appear within five seconds of telemetry ingestion.
- Live map remains usable with at least 1,000 visible vehicles.
- Common vehicle and trip queries return within two seconds under expected MVP load.
- Large reports can run asynchronously after MVP if synchronous generation exceeds acceptable latency.

### Scalability

- Ingestion, processing, real-time delivery, alert evaluation, and report generation must have clear boundaries so they can scale independently later.
- Do not introduce distributed architecture until scale or reliability needs justify it.

### Availability and Reliability

- Telemetry ingestion must tolerate temporary processing/database failures without silent message loss.
- Failed processing supports retry or operator-visible failure state.
- Offline detection must be based on telemetry freshness, not browser connection state.

### Security

- Encrypt traffic in transit.
- Store secrets hashed or encrypted as appropriate.
- Enforce user and device authentication separately.
- Rate-limit ingestion and APIs.
- Audit security-sensitive and administrative actions.
- Prevent cross-organization access in APIs, hub subscriptions, reports, and exports.

### Privacy

- Location data is visible only to authorized users.
- Retention periods must be configurable.
- Driver personal information is access-controlled.
- Exports must honor the same permissions as API views.

### Observability

Track:

- Telemetry ingestion rate.
- Processing delay.
- Failed messages.
- Connected devices.
- Offline devices.
- Active real-time clients.
- Alert generation rate.
- Database health.
- Queue or worker health if queues are introduced.

## Boundaries

Always:

- Preserve organization isolation in every query and command.
- Store device timestamp and server receipt timestamp.
- Validate and authenticate telemetry before processing.
- Keep raw protocol details out of domain entities.
- Write tests for domain rules and authorization boundaries.
- Run build and relevant tests before marking implementation complete.
- Update this spec when scope or decisions change.

Ask first:

- Changing the chosen frontend stack.
- Adding a message broker, Redis, TimescaleDB dependency, or Orleans.
- Adding billing, mobile app, route optimization, AI recommendations, or predictive maintenance.
- Changing authentication strategy.
- Adding external paid services.
- Expanding MVP from circular to polygon geofences.
- Introducing microservices.

Never:

- Commit secrets, device keys, production credentials, or customer data.
- Let UI filtering substitute for server authorization.
- Silently drop invalid telemetry.
- Overwrite historical trips, assignments, maintenance, or audit records without traceability.
- Expose one organization's vehicles, telemetry, reports, or users to another organization.
- Remove failing tests to pass a build.

## Success Criteria

The MVP specification is ready for planning when:

- The user approves or corrects the assumptions.
- The first build slice is chosen.
- The frontend approach is confirmed.
- The ingestion priority is confirmed: HTTP-only first or HTTP plus MQTT.
- Persistence decisions are confirmed: PostgreSQL-only first or PostgreSQL plus TimescaleDB.

The MVP implementation is complete when:

- Authorized users can manage organizations, users, vehicles, drivers, devices, and assignments.
- Accepted telemetry updates latest vehicle state and live tracking without manual refresh.
- Moving, idle, stopped, offline, and unknown statuses are calculated from configurable rules.
- Dispatchers can search, filter, select, follow, and inspect vehicles on the map.
- Trips are detected and route history is viewable.
- Circular geofence entry and exit events are generated.
- Overspeed, idle, and offline alerts can be created, acknowledged, assigned, noted, and resolved.
- Dashboard metrics and CSV exports respect permissions.
- Audit logs record administrative and security-sensitive actions.
- Acceptance tests cover telemetry ingestion, organization isolation, live updates, trip detection, geofence events, alert suppression, and exports.

## Open Questions

1. Should MQTT be pulled into Phase 1 despite the current HTTP-first decision?
2. Are the initial retention defaults acceptable: raw telemetry 30 days, normalized telemetry 13 months, audit logs 7 years?
3. Is the expected pilot scale acceptable: up to 1,000 visible vehicles per organization with 15-30 second telemetry intervals?
4. Are driver documents and vehicle documents required in the first implementation slice, or can object storage wait?
5. Which CSV reports are mandatory for the first release: trips, vehicle activity, alerts, geofence events, or all listed MVP reports?
6. Which timezone behavior is required for reports: organization default timezone, user timezone, or selectable timezone?
