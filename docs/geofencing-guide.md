# Geofencing Guide

This guide explains geofencing in Fleety for fleet managers, dispatchers, operations teams, and administrators. It avoids technical implementation details and focuses on what the feature does, how to use it, and what to expect.

## What Geofencing Means

A geofence is a virtual boundary on the map.

Fleety uses geofences to answer questions such as:

- Did a vehicle enter a depot?
- Did a vehicle leave a customer site?
- Which vehicles crossed a service area boundary?
- When did a vehicle enter or exit a restricted location?
- Should an operations alert be created for a geofence event?

Geofences do not move vehicles or control devices. They watch incoming vehicle location data and record when a vehicle crosses a configured boundary.

## Main Terms

**Geofence**

A saved map area that Fleety monitors.

**Circle geofence**

A round geofence with a center point and radius in meters. This is useful for depots, yards, warehouses, service points, customer locations, or parking areas.

**Polygon geofence**

A custom multi-point shape. This is useful for irregular areas such as industrial sites, ports, terminals, campuses, or service regions.

**Vehicle group**

A group of vehicles. Geofences are assigned to vehicle groups. A geofence applies to a vehicle only when the vehicle belongs to one of the geofence's assigned groups.

**Geofence event**

A recorded entry or exit:

- `GeofenceEntered`
- `GeofenceExited`

**Alert rule**

A rule that decides whether a geofence event should create an alert. Geofence events can exist without alerts if no active matching alert rule exists.

## What Fleety Supports Today

Fleety currently supports:

- Circle geofences
- Polygon geofences
- Geofence assignment to vehicle groups
- Geofence activation and deactivation
- Map-based circle center selection
- Map-based polygon vertex creation
- Geofence overlays on the live map
- Geofence entry and exit detection from accepted telemetry
- Debounced geofence events to reduce GPS jitter noise
- Geofence event history
- Geofence event CSV export
- Realtime geofence event feed on the live tracking page
- Geofence alert rules
- Alert creation from confirmed geofence events
- Alert acknowledgement and resolution

## How Geofences Are Applied

Geofences are applied through vehicle groups.

Example:

- A geofence named `Main Depot` is assigned to the `Delivery Vans` group.
- Vehicle `VAN-101` belongs to `Delivery Vans`.
- Fleety checks `VAN-101` against `Main Depot`.
- Vehicle `TRUCK-202` belongs to `Long Haul Trucks`.
- Fleety does not check `TRUCK-202` against `Main Depot` unless that group is also assigned to the geofence.

This means vehicle group setup matters. If a vehicle is in the wrong group, it may not be monitored by the expected geofences.

## Creating Geofences

Use `/geofences` in the browser.

### Circle Geofence

Use a circle geofence when the area is roughly round or when approximate coverage is enough.

Typical steps:

1. Open `/geofences`.
2. Choose `Circle`.
3. Enter a name and category.
4. Set the center latitude and longitude, or click the map to choose the center.
5. Enter the radius in meters.
6. Select one or more vehicle groups.
7. Save the geofence.

Good uses for circle geofences:

- Depots
- Parking yards
- Warehouses
- Customer locations
- Fuel or service points

### Polygon Geofence

Use a polygon geofence when the monitored area has an irregular shape.

Typical steps:

1. Open `/geofences`.
2. Choose `Polygon`.
3. Enter a name and category.
4. Click the map to add polygon points in order.
5. Remove or clear points if needed before saving.
6. Select one or more vehicle groups.
7. Save the geofence.

Good uses for polygon geofences:

- Large sites with uneven boundaries
- Ports and terminals
- Construction areas
- Customer campuses
- Service regions

Polygon rings are closed automatically. You do not need to click the first point again at the end.

## Geofence Status

A geofence can be active or inactive.

**Active**

Fleety monitors the geofence for assigned vehicle groups.

**Inactive**

Fleety keeps the geofence saved, but does not use it for new entry or exit detection.

Use inactive status when a geofence should be paused temporarily without deleting or rebuilding it.

## How Entry and Exit Detection Works

Fleety receives telemetry from tracking devices. Telemetry includes the vehicle location and timestamp.

For each accepted telemetry point, Fleety checks active geofences assigned to that vehicle's group.

Fleety keeps track of whether the vehicle was last known to be inside or outside each geofence.

The first observation only establishes the starting state:

- If the first known point is inside, Fleety records that the vehicle is inside.
- If the first known point is outside, Fleety records that the vehicle is outside.
- No entry or exit event is created for the first observation.

Events are created only when Fleety later confirms a change:

- Outside to inside creates `GeofenceEntered`.
- Inside to outside creates `GeofenceExited`.

## Debounce and GPS Noise

GPS locations can jump slightly, especially near a boundary. Without protection, a vehicle parked near a geofence edge could appear to enter and exit repeatedly.

Fleety reduces this noise with geofence boundary debounce.

Current behavior:

- A boundary change starts as a pending transition.
- The vehicle must remain in the changed state for the configured debounce window.
- The default debounce window is 60 seconds.
- If the vehicle returns to the previous state before the window finishes, no event is created.
- If the changed state is still confirmed after the window, Fleety creates one event.

Example:

1. A vehicle is outside a depot geofence.
2. One GPS point appears inside the depot.
3. Fleety starts a pending entry, but does not create an event yet.
4. If the vehicle is still inside after the debounce window, Fleety creates `GeofenceEntered`.
5. If the next point moves back outside before confirmation, Fleety clears the pending entry and creates no event.

This keeps event history, live feed items, and alerts cleaner.

## Geofence Event History

Use `/geofence-events` to review entry and exit history.

The page supports filters for:

- Vehicle group
- Vehicle
- Geofence
- Event type
- Date range

Event rows show:

- Vehicle
- Vehicle group
- Geofence
- Event type
- Event timestamp
- Event location
- Source telemetry record

Use this page when investigating where a vehicle was and when it crossed a monitored boundary.

## CSV Export

Geofence events can be exported to CSV.

The export uses the same filters and authorization scope as the event history page. If a user can only see certain vehicle groups, exported rows are limited the same way.

Use CSV export for:

- Operational reviews
- Customer reporting
- Internal investigations
- Offline analysis

## Live Map Geofence Overlays

Use `/live` to see active geofences on the live tracking map.

The live map can show:

- Circle geofence overlays
- Polygon geofence overlays
- Vehicle markers
- Recent trail for the selected vehicle
- Recent realtime geofence event feed

When a vehicle group filter is selected, the map shows only geofences assigned to that group.

Vehicles without valid coordinates remain visible in the vehicle list but do not appear as map markers.

## Realtime Geofence Events

When a geofence entry or exit is confirmed, Fleety publishes a realtime event to connected live tracking users who are allowed to see it.

The live tracking page can show recent geofence activity during the current session.

Realtime events are based on persisted geofence events. Pending boundary changes do not appear in the realtime feed until confirmed.

## Geofence Alerts

Geofence events and alerts are related, but they are not the same thing.

A geofence event is the fact that a vehicle entered or exited a geofence.

An alert is an operational item created from a matching alert rule.

Alert rules can match:

- Entered events
- Exited events
- Entered or exited events

Alert rules are assigned to vehicle groups and have a severity.

Example:

- Rule: Create a high-severity alert when `Delivery Vans` exit `Main Depot`.
- Vehicle `VAN-101` exits the depot.
- Fleety confirms the exit after debounce.
- Fleety records `GeofenceExited`.
- The active matching rule creates an alert.

If no active matching alert rule exists, Fleety still records the geofence event, but no alert is created.

## Alert Suppression

Alert rules include a suppression window.

Suppression prevents repeated active alerts for the same kind of geofence situation.

Current behavior:

- Open and acknowledged alerts can suppress later matching alerts.
- Resolved alerts do not suppress later alerts.
- Suppression is scoped to the same rule, vehicle, geofence, source type, and event-time window.
- A suppression window of `0` disables this extra suppression.

Debounce and suppression solve different problems:

- Debounce prevents noisy geofence events before they are recorded.
- Alert suppression prevents duplicate active alerts after events are recorded.

## Permissions and Visibility

Fleety enforces organization and vehicle-group access.

Users only see geofences, events, alerts, and live updates that belong to their organization and allowed vehicle groups.

This affects:

- Geofence event history
- CSV exports
- Live map overlays
- Realtime event feed
- Alert lists
- Alert actions

## Practical Examples

### Depot Arrival

Goal: Know when delivery vehicles arrive at the depot.

Setup:

- Create a circle geofence around the depot.
- Assign it to the delivery vehicle group.
- Create an alert rule for `Entered` if arrival alerts are needed.

Result:

- Fleety records confirmed entries.
- The live page receives realtime entry events.
- Alerts are created only if the alert rule is active and matching.

### Unauthorized Departure

Goal: Detect when vehicles leave a yard after hours.

Setup:

- Create a geofence around the yard.
- Assign it to the relevant vehicle group.
- Create an alert rule for `Exited`.

Current limitation:

- Fleety does not yet support active schedules for alert rules, so after-hours-only behavior is not implemented yet.

### Customer Site Reporting

Goal: Export when vehicles entered or exited a customer location.

Setup:

- Create a geofence around the customer site.
- Assign the right vehicle groups.
- Use `/geofence-events` with date and geofence filters.
- Export CSV.

Result:

- The CSV contains authorized matching event rows.

## Common Mistakes

**The geofence exists but no events are created**

Check that:

- The geofence is active.
- The vehicle belongs to an assigned vehicle group.
- The tracking device is assigned to the vehicle.
- Telemetry is being accepted.
- The vehicle actually crossed the boundary after the first observation.
- The boundary change lasted long enough to pass debounce.

**Events exist but no alerts are created**

Check that:

- An active alert rule exists.
- The rule is assigned to the vehicle's group.
- The rule event mode matches the event type.
- Alert suppression is not preventing a duplicate alert.

**The live map does not show a vehicle inside a geofence**

Check that:

- The vehicle has recent valid coordinates.
- The selected vehicle group filter includes the relevant group.
- The geofence is active.
- The geofence is assigned to the vehicle's group.

**Too many events near a boundary**

Current debounce reduces short-term GPS jitter. If events are still too noisy, the geofence may be too tight around the real-world area. Increasing the radius or simplifying a polygon can help. Distance-based hysteresis buffers are not implemented yet.

## Current Limitations

The current geofencing feature does not yet include:

- Direct vehicle-level geofence assignment
- Drag handles for polygon editing
- Polygon snapping
- Undo for polygon editing
- GeoJSON import or export
- Distance-based hysteresis buffers
- Alert schedules
- Alert notification delivery
- Alert assignment, notes, and escalation
- Overspeed, idle, or offline alert rule evaluation

## Best Practices

- Assign geofences to vehicle groups deliberately.
- Keep geofence names clear, such as `Main Depot`, `North Yard`, or `Customer A Site`.
- Use categories consistently, such as `Depot`, `Customer`, `Restricted`, or `Service`.
- Avoid drawing geofences too tightly around roads or entrances.
- Use polygon geofences for irregular sites.
- Use circle geofences for simple sites.
- Test new geofences with known vehicle movement before relying on alerts.
- Use event history before alerts when investigating whether geofence detection itself is working.

## Quick Checklist

To make a geofence operational:

- [ ] Create the geofence.
- [ ] Assign at least one vehicle group.
- [ ] Keep the geofence active.
- [ ] Confirm vehicles have active tracking devices.
- [ ] Confirm telemetry is being accepted.
- [ ] Review `/geofence-events` for confirmed events.
- [ ] Create alert rules only if operational alerts are needed.
- [ ] Review `/alerts` for alert workflow.
