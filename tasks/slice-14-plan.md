# Slice 14 Plan: Trip CSV Export

## Overview

Add CSV export for filtered trip history as the next Phase 2 vertical slice. The slice should reuse the existing trip history authorization and filter path, expose a downloadable `GET /api/trips/export.csv` endpoint, add an export action to `/trips`, and update project memory and user documentation. Vehicle activity export remains a follow-up unless this slice finishes with enough margin and a stable report contract is already obvious.

## Architecture Decisions

- Reuse `TripHistoryService` filtering and vehicle-group authorization so exported rows match the visible trip list.
- Keep CSV formatting in application code behind a small exporter service so API and future report endpoints can share escaping, headers, and date/number formatting.
- Use invariant, RFC-friendly values in CSV: ISO-8601 timestamps, meters/seconds numeric values, stable status text, plate number, optional driver name, and route point count.
- Defend against spreadsheet formula injection for text cells by escaping cells that start with formula-control characters.
- Keep export synchronous for this slice, bounded by the existing trip list maximum unless a separate export limit is explicitly introduced.

## Task List

### Task 1: Define Trip Export Contract

- [ ] Decide the CSV columns and ordering for trip history export.
- [ ] Add an application-level export DTO or row formatter that uses existing `TripSummaryDto` data.
- [ ] Add focused unit coverage for headers, date formatting, numeric formatting, null driver values, and CSV cell escaping.

### Task 2: Add Trip CSV Export Service

- [ ] Add a service method that accepts `TripHistoryListRequest` and returns CSV bytes/string plus a deterministic filename.
- [ ] Reuse `TripHistoryService.ListAsync` so organization and vehicle-group access rules remain identical to list reads.
- [ ] Cover filtered export and restricted vehicle-group behavior in application tests or endpoint tests.

### Checkpoint: Export Core

- [ ] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice14\`
- [ ] Focused trip export tests pass.

### Task 3: Expose `GET /api/trips/export.csv`

- [ ] Add an authenticated minimal API endpoint under `/api/trips/export.csv`.
- [ ] Accept the same query parameters as `GET /api/trips`: `vehicleId`, `driverId`, `vehicleGroupId`, `status`, `from`, `to`, and `limit`.
- [ ] Return `text/csv; charset=utf-8` with a `Content-Disposition` attachment filename.
- [ ] Add E2E coverage for unauthenticated rejection, successful CSV content, filters, and vehicle-group restriction.

### Task 4: Add `/trips` Export Action

- [ ] Add an export link/button to the protected `/trips` page using the current filter values.
- [ ] Preserve the current page state and avoid triggering Blazor form submission side effects.
- [ ] Add UI smoke coverage that the authenticated `/trips` render includes the export action and expected query URL shape.

### Checkpoint: User Flow

- [ ] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice14\`
- [ ] Manual or HTTP smoke confirms signed-in export returns a CSV attachment.

### Task 5: Update Docs and Project Memory

- [ ] Update `context.md` with trip CSV export state and next Phase 2 target.
- [ ] Update `docs/architecture-context.md` with the exporter service/API shape.
- [ ] Update `docs/next-iteration-context.md` to move trip CSV export out of next scope.
- [ ] Update `docs/user-manual.md` with the `/trips` export workflow and endpoint.
- [ ] Record final verification results in `tasks/slice-14-todo.md`.

### Final Checkpoint

- [ ] Release build passes.
- [ ] Full Release test suite passes.
- [ ] Exported CSV rows match the visible trip filters and authorization scope.
- [ ] Next slice can address vehicle activity export or trip recalculation/audit behavior.

## Risks and Mitigations

| Risk | Impact | Mitigation |
| --- | --- | --- |
| Export diverges from visible trip list authorization | High | Route all export reads through the existing `TripHistoryService.ListAsync` path. |
| CSV opens unsafely in spreadsheet tools | Medium | Escape text values that start with `=`, `+`, `-`, `@`, tab, or carriage return. |
| Large exports become slow | Medium | Keep the existing bounded limit for this slice; defer async report jobs until measured need. |
| Timezone expectations are unresolved | Medium | Use UTC/offset-preserving ISO-8601 values now and record timezone behavior as an open reporting decision. |

## Open Questions

- Should the first export include only the current page/list limit, or should CSV use a larger export-specific maximum?
- Should trip CSV include coordinates/start-end locations now, or wait until reverse geocoding/location labeling exists?
- Should vehicle activity export be Slice 15, or should Slice 15 address trip recalculation and audit behavior first?
