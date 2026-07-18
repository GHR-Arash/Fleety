# Slice 52 Plan: Vehicle Maintenance Availability Indicators

## Goal

Surface vehicles with due scheduled maintenance as unavailable in dispatcher-facing views without adding new schema.

## Scope

- Use scheduled maintenance records with `ScheduledAt <= now` as the current unavailable signal.
- Add maintenance availability fields to vehicle and live-tracking read DTOs.
- Show maintenance badges in `/vehicles` and `/live`.
- Count unavailable vehicles in the dashboard maintenance summary.
- Keep completed and cancelled records from marking vehicles unavailable.

## Verification

- Build the solution.
- Run focused application, infrastructure, and UI tests.
- Run the full solution test suite.
