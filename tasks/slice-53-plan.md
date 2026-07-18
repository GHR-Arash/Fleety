# Slice 53 Plan: Phase 5 CSV Exports

## Goal

Add the remaining MVP report CSV exports for idle vehicles, offline vehicles, active driver activity, and maintenance records.

## Scope

- Reuse authorized vehicle activity report rows for idle, offline, and driver activity exports.
- Reuse authorized maintenance record service rows for maintenance exports.
- Add report API endpoints under `/api/reports`.
- Add export links on `/reports`.
- Add focused CSV and endpoint tests.

## Verification

- Build the solution.
- Run focused report tests.
- Run the full solution test suite.
