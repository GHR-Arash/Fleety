# Idle and Offline Alerts

## What They Mean

An idle alert means a vehicle is on but not moving for longer than the time you choose.

An offline alert means Fleety has not received fresh tracking data from a vehicle for longer than the time you choose.

## When To Use Them

Use idle rules to spot wasted fuel, long waiting times, or vehicles staying parked with ignition on.

Use offline rules to spot tracking gaps, device problems, weak network coverage, or vehicles that stopped reporting.

## How To Configure

Go to `/alert-rules`.

For an idle rule:

- Choose `Idle`.
- Set how many seconds a vehicle may stay idle before an alert is created.
- Pick the vehicle groups the rule applies to.

For an offline rule:

- Choose `Offline`.
- Set how many seconds a vehicle may go without fresh telemetry before an alert is created.
- Pick the vehicle groups the rule applies to.

## What Happens Next

Matching alerts appear on `/alerts`.

The same vehicle will not create repeated duplicate alerts during the suppression window.

Resolve an alert when the situation is handled.
