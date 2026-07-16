# Slice 20 Todo: Historical Activity Dashboard Cards

## Phase 1: UI Cards

- [x] Add Reports page summary calculations over current preview rows.
- [x] Compute vehicles shown from `rows.Count`.
- [x] Compute active trip total from `ActiveTripCount`.
- [x] Compute completed trip total from `CompletedTripCount`.
- [x] Compute total distance from `DistanceMeters`.
- [x] Compute total duration from `DurationSeconds`.
- [x] Render summary cards above the preview table.
- [x] Add stable `data-testid` hooks for card values.
- [x] Ensure empty results show zero/default card values.

## Phase 2: Tests

- [x] Extend in-memory vehicle activity test data to prove aggregation.
- [x] Assert Reports page vehicle count card.
- [x] Assert active trips card.
- [x] Assert completed trips card.
- [x] Assert total distance card.
- [x] Assert total duration card.
- [x] Keep existing preview table/export assertions.
- [x] Run `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj -p:BaseOutputPath=.artifacts\debug-bin-slice20-e2e\`.

## Phase 3: Docs and Verification

- [x] Update `context.md`.
- [x] Update `docs/architecture-context.md`.
- [x] Update `docs/next-iteration-context.md`.
- [x] Update `docs/user-manual.md`.
- [x] Run release build with `.artifacts\release-bin-slice20\`.
- [x] Run full release tests with `.artifacts\release-bin-slice20\`.
- [x] Record any blocked commit or verification limitation in the final handoff.

## Deferred

- [ ] Dedicated aggregate report API.
- [ ] Dedicated aggregate database query.
- [ ] Chart visualizations.
- [ ] Dashboard card drilldowns.
- [ ] Preview pagination.
- [ ] Route-point-derived in-window distance calculation.
