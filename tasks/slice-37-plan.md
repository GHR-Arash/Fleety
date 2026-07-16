# Slice 37 Plan: Trip Recalculation Replay

## Goal

Make `POST /api/trips/{tripId}/recalculate` rebuild the stored trip route and derived trip fields from persisted telemetry instead of only returning the current trip detail.

## Scope

- Keep the existing trip-history authorization behavior.
- Keep the existing `Trip.RecalculationRequested` audit action.
- Load the persisted trip entity and route points for mutation.
- Load telemetry for the selected trip vehicle within the current trip time window.
- Rebuild route points, distance, telemetry references, and timing fields from the historical telemetry.
- Return the updated trip detail after persistence.
- Document the behavior in the current project context and user manual.

## Non-Goals

- Do not split or merge trips across adjacent trip windows.
- Do not create new trips during recalculation.
- Do not add a new public API shape unless the existing response cannot represent the result.

## Verification

- Domain tests cover replay route/distance/timing behavior.
- Application tests cover mutation, audit, authorization failure, and no-telemetry failure.
- Infrastructure tests cover bounded telemetry ordering and trip loading with route points.
- Endpoint tests keep recalculation wired through the API.
- Run focused tests, then the full solution test suite.
