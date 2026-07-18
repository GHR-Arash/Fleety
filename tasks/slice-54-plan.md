# Slice 54 Plan: Organization Timezone Report Behavior

## Goal

Make report and dashboard date filters resolve through the current organization's default timezone and format CSV/report timestamps consistently.

## Scope

- Add a shared organization timezone resolver with UTC fallback for legacy invalid values.
- Validate organization settings updates so new timezone values must be recognized by the host system.
- Convert date-only report/dashboard filters to organization-local start/end-of-day bounds.
- Add `fromDate` and `toDate` date-only query parameters to report and dashboard endpoints while preserving existing `from` and `to` offset parameters.
- Format vehicle activity and maintenance report CSV timestamps in the organization timezone.
- Update `/reports` and `/dashboard` timestamp labels to use the organization timezone.

## Verification

- Build the solution.
- Run focused application timezone/report tests.
- Run focused report and dashboard E2E API tests.
- Run the full solution test suite.
