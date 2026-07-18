# Slice 55 Plan: Automatic Maintenance Due Generation

## Goal

Create scheduled maintenance records automatically when active maintenance plan due markers are reached by date, odometer, or engine-hour readings.

## Scope

- Add an idempotent application service that scans active plans and active vehicles in the current organization.
- Generate one scheduled record per active plan and vehicle when any next-due marker is reached.
- Prevent duplicates when a scheduled record already exists for the same plan and vehicle.
- Respect vehicle-group authorization when generating due records.
- Run due generation before maintenance record list and dashboard summary reads, and expose `POST /api/maintenance-records/generate-due`.
- Keep the existing maintenance schema unchanged.

## Verification

- Build the solution.
- Run focused application maintenance tests.
- Run focused maintenance records API tests.
- Run the full solution test suite or individual project suites if the solution wrapper times out.
