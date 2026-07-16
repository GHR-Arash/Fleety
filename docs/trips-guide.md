# Trips Guide

This guide explains trips and trip calculation in Fleety for fleet managers, dispatchers, operations teams, and administrators. It avoids developer details and focuses on what the platform records, how trip history is calculated, how to use it, and what to expect.

## What a Trip Means

A trip is a detected period of vehicle movement.

Fleety uses incoming tracking device data to decide when a vehicle starts moving, where it went, how far it traveled, and when the movement ended.

Trips help answer questions such as:

- When did a vehicle start and stop moving?
- Which vehicle completed a route?
- Which driver was assigned during the trip?
- How far did the vehicle travel?
- What route points were recorded?
- Which trips should appear in activity reports?

Trips are calculated automatically from accepted telemetry. A user does not manually start or stop a trip in the current platform.

## Main Terms

**Telemetry**

Location and vehicle data sent by a tracking device. It usually includes timestamp, latitude, longitude, speed, heading, ignition state, and other optional values.

**Accepted telemetry**

Telemetry that passes validation, belongs to an active device, and has an active device-to-vehicle assignment. Only accepted telemetry is used for trip calculation.

**Trip**

A saved movement record for one vehicle. It includes start time, end time when completed, status, distance, route point count, and related vehicle/driver context.

**Active trip**

A trip that has started but has not been completed yet.

**Completed trip**

A trip that Fleety has ended after the vehicle stopped long enough.

**Route point**

A saved location point inside a trip route. Route points are used to show the trip route on the map and calculate distance.

**Trip recalculation**

An audited action that rebuilds an existing trip from stored telemetry inside that trip's current time window.

## What Fleety Supports Today

Fleety currently supports:

- Automatic trip start from moving telemetry
- Automatic trip completion after stopped telemetry lasts long enough
- Active and completed trip history
- Stored route points for valid coordinates
- Trip distance calculated from route point segments
- Trip duration based on start/end or last telemetry timestamps
- Driver context when a driver assignment is active
- Trip list, trip detail, and trip route APIs
- Trip history page at `/trips`
- Trip route map with start/end markers
- Trip CSV export
- Trip recalculation from stored telemetry
- Vehicle activity reports that use trips and route points

## How Trips Are Created

Trips are created from accepted telemetry.

Typical flow:

1. A tracking device sends telemetry.
2. Fleety validates the telemetry and resolves the assigned vehicle.
3. Fleety updates the latest vehicle state.
4. Fleety checks whether the telemetry shows movement.
5. If the vehicle is moving and has no active trip, Fleety starts a new trip.
6. Later accepted telemetry for the same vehicle updates the active trip.
7. If the vehicle stays stopped long enough, Fleety completes the trip.

This means trip history depends on telemetry quality and assignment setup. If the tracking device is not assigned to the vehicle, telemetry will not become trip history.

## When a Trip Starts

A trip starts when Fleety receives accepted telemetry that counts as moving and the vehicle does not already have an active trip.

Current movement logic:

- Speed at or above the configured movement threshold counts as moving.
- Ignition on with speed above zero also counts as moving.
- Stopped telemetry does not start a trip.

Example:

- Vehicle `VAN-101` sends telemetry at `08:00`.
- Speed is `35 kph`.
- No active trip exists for that vehicle.
- Fleety starts a new active trip at `08:00`.

## How a Trip Is Updated

After a trip has started, newer accepted telemetry for the same vehicle updates the active trip.

Fleety updates:

- Last telemetry timestamp
- Last telemetry record
- Last movement timestamp when the vehicle is moving
- Route points when the telemetry has valid coordinates
- Distance when a new route point is added

Out-of-order telemetry is still stored in telemetry history, but it does not move an active trip backward.

## Route Points

Route points are the saved path of a trip.

A route point is added when accepted trip telemetry has valid coordinates.

Route points include:

- Timestamp
- Latitude
- Longitude
- Speed when available
- Heading when available
- Source telemetry record
- Sequence number

The trip route map and route point table use these stored route points.

## Distance Calculation

Trip distance is calculated from route point segments.

In plain language:

1. Fleety saves the first valid route point.
2. When a later valid route point is added, Fleety measures the distance between the previous point and the new point.
3. That segment distance is added to the trip total.
4. The total trip distance is the sum of all route point segments.

Example:

- Point 1: Depot
- Point 2: Main road
- Point 3: Customer site
- Trip distance = distance from Point 1 to Point 2 plus distance from Point 2 to Point 3.

Distance is based on coordinates. It is not currently based on odometer readings, road-network routing, or map-matched roads.

## Duration Calculation

Trip duration is calculated from timestamps.

For completed trips:

- Duration = trip end time minus trip start time.

For active trips:

- Duration = latest telemetry time minus trip start time.

If timestamp data would produce a negative duration, Fleety protects the display by showing a non-negative duration.

## When a Trip Ends

A trip ends when the vehicle has stopped for the configured stop duration.

Current default stop duration:

- 5 minutes

Example:

1. A vehicle starts moving at `08:00`.
2. The vehicle reports movement until `08:40`.
3. The vehicle sends stopped telemetry at `08:42`.
4. The vehicle is still stopped at `08:47`.
5. Fleety completes the trip because the stopped period reached the configured stop duration.

The completed trip end time uses the telemetry timestamp that confirms the stop duration.

## Active vs Completed Trips

**Active trip**

- The vehicle is currently considered in a trip.
- `EndedAt` is empty.
- Duration grows as newer telemetry arrives.
- More route points may still be added.

**Completed trip**

- The trip has an end timestamp.
- The trip no longer receives normal live trip updates.
- It remains visible in trip history and reports.
- It can be recalculated from stored telemetry.

## Driver Context

Trips can include driver context when a driver assignment exists.

The trip stores the driver that was active when the trip started. Driver assignment history is important because it affects who appears on trip history rows.

Common setup requirement:

- Assign the driver to the vehicle before movement begins if the trip should show that driver.

## Trip History Page

Use `/trips` in the browser to review trip history.

The page shows:

- Group, vehicle, driver, status, and date filters
- Trip result list
- Selected trip metrics
- Route map when stored route points exist
- Stored route point table
- CSV export for the current filters

Use this page to investigate vehicle movement, review completed trips, and check the stored route path.

## Trip History APIs

Trip history endpoints require a signed-in user:

- `GET /api/trips`
- `GET /api/trips/{tripId}`
- `GET /api/trips/{tripId}/route`
- `GET /api/trips/export.csv`
- `POST /api/trips/{tripId}/recalculate`

Trip list supports filters for:

- Vehicle
- Driver
- Vehicle group
- Status
- Date range
- Limit

The same organization and vehicle-group access rules apply to the page, JSON APIs, and CSV export.

## CSV Export

Trip history can be exported to CSV.

The export uses the same filters and authorization scope as the trip list. If a user can only see certain vehicle groups, exported rows are limited the same way.

Use trip CSV export for:

- Operational reviews
- Customer reporting
- Internal investigations
- Driver or vehicle activity analysis
- Offline spreadsheet work

## Trip Recalculation

Trip recalculation rebuilds an existing trip from stored telemetry.

Use recalculation when the stored trip route or totals need to be refreshed from the telemetry history that Fleety already has.

Current behavior:

- Recalculation is authenticated.
- Recalculation is organization-scoped.
- Vehicle-group permissions are enforced.
- The action is audit logged as `Trip.RecalculationRequested`.
- Fleety loads the existing trip.
- Fleety loads telemetry for the same vehicle inside the current trip time window.
- Fleety rebuilds route points.
- Fleety recalculates distance from route point segments.
- Fleety updates start, end, last telemetry, and movement timing fields from the replayed telemetry.
- Fleety returns the updated trip detail.

Recalculation does not:

- Create a new trip
- Delete the trip
- Split one trip into multiple trips
- Merge nearby trips together
- Pull in telemetry outside the current trip time window
- Change historical device assignments
- Use map road routing or odometer readings

## What Recalculation Is Useful For

Recalculation is useful when:

- More telemetry exists than the trip originally captured.
- Route points need to be rebuilt from stored telemetry.
- Distance should be refreshed from the stored coordinate path.
- A support or operations user wants to refresh one trip without rebuilding all history.

Example:

1. A trip currently has 2 route points.
2. Stored telemetry contains 5 accepted points inside the trip time window.
3. Recalculation replays those 5 points.
4. The trip route point count becomes 5.
5. Distance is recalculated from the 5-point route.

## What Recalculation Cannot Fix

Recalculation can only use telemetry that already exists inside the trip's current time window.

It cannot fix:

- Missing telemetry that was never received
- Telemetry rejected because the device was invalid or unassigned
- Incorrect vehicle assignment at the time telemetry was received
- A trip that should have started earlier than its current start time
- A trip that should have ended later than its current end time
- A trip that should be split or merged
- GPS coordinates that are inaccurate but still valid

If the needed telemetry is outside the trip window, current recalculation will not include it.

## Vehicle Activity Reports

Trips are used in vehicle activity reports.

The vehicle activity report can show:

- Trip count
- Completed trip count
- Active trip count
- Distance
- Duration
- Route point count

When a date range is selected, report duration is clipped to the selected period.

For distance, Fleety uses stored route points inside the selected period when there are enough points. If route data inside the period is too sparse, Fleety falls back to the trip's stored full distance.

## Permissions and Visibility

Trip history follows organization and vehicle-group access rules.

Users only see trips that belong to their organization and allowed vehicle groups.

This affects:

- Trip history page
- Trip detail
- Route points
- CSV export
- Trip recalculation
- Vehicle activity reports

## Practical Examples

### Normal Delivery Trip

Goal: Review a vehicle delivery route.

Flow:

- Vehicle starts moving from the depot.
- Fleety starts an active trip.
- Telemetry adds route points during the drive.
- Vehicle stops at the destination long enough.
- Fleety completes the trip.
- Dispatcher reviews the trip on `/trips`.

### Missing Driver on a Trip

Goal: Understand why a trip has no driver.

Likely reason:

- No active driver assignment existed when the trip started.

What to check:

- Driver assignment history for that vehicle.
- Whether the assignment started before the trip start time.

### Trip Distance Looks Too Low

Goal: Investigate a short distance total.

What to check:

- Whether the trip has enough route points.
- Whether telemetry was accepted during the trip.
- Whether the device sent valid coordinates.
- Whether recalculation finds additional stored telemetry inside the trip window.

### Trip Does Not Appear

Goal: Understand why there is no trip.

What to check:

- The device was active.
- The device was assigned to the vehicle.
- Telemetry was accepted.
- Telemetry showed movement.
- The user has access to the vehicle group.
- Filters on `/trips` are not hiding the trip.

## Common Mistakes

**The vehicle moved but no trip was created**

Check that:

- Telemetry was accepted.
- The tracking device was active.
- The tracking device was assigned to the vehicle.
- The movement speed or ignition/speed combination met the movement rule.
- The user is looking at the right vehicle group and date range.

**Trip exists but route map is empty**

Check that:

- The trip has route points.
- The telemetry included valid coordinates.
- Browser map tiles can load from the tile provider.

**Trip distance looks wrong**

Check that:

- Route points are present and ordered.
- GPS data is not sparse.
- GPS points are not noisy or inaccurate.
- Recalculation has been tried if stored telemetry exists inside the trip window.

**Trip is still active**

Check that:

- The vehicle has sent stopped telemetry.
- The stopped period reached the configured stop duration.
- Newer telemetry is still being accepted.

**Trip recalculation changes less than expected**

Remember:

- Recalculation only uses telemetry inside the trip's current time window.
- It does not expand the trip window.
- It does not split or merge trips.
- It cannot use telemetry that was rejected or never received.

## Current Limitations

The current trip feature does not yet include:

- Manual trip start or stop
- Manual trip editing
- Trip split or merge workflows
- Bulk trip recalculation
- Odometer-based distance calculation
- Road-network or map-matched distance
- Route optimization
- Planned route comparison
- Driver mobile confirmation
- Maintenance or fuel workflows
- Trip approval workflow

## Best Practices

- Keep tracking devices active and assigned to the correct vehicles.
- Assign drivers before trips begin when driver history matters.
- Use clear vehicle groups so access and reporting are predictable.
- Review trip route points when distance looks unusual.
- Use recalculation before assuming stored trip totals are final.
- Use CSV export for offline review and customer reporting.
- Use vehicle activity reports for fleet-level summaries instead of reviewing every trip one by one.

## Quick Checklist

To get reliable trip history:

- [ ] Vehicle exists and is active.
- [ ] Tracking device exists and is active.
- [ ] Device is assigned to the vehicle.
- [ ] Driver is assigned if driver attribution is needed.
- [ ] Telemetry is accepted.
- [ ] Telemetry includes valid coordinates.
- [ ] Movement telemetry is sent when the vehicle starts driving.
- [ ] Stopped telemetry is sent after the trip ends.
- [ ] Review `/trips` for trip history.
- [ ] Use recalculation when a stored trip needs to be refreshed from telemetry history.
