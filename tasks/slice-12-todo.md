# Slice 12 Todo: Trip History APIs and UI

## Task 1: Add Trip Query DTOs and Repository Contract

**Description:** Define the application-level request, DTO, and query-row types needed for trip list, detail, and route reads.

**Acceptance criteria:**

- [x] Trip list request supports vehicle, driver, vehicle group, status, date range, and limit filters.
- [x] Trip summary/detail DTOs include identifiers, vehicle/driver summaries, timestamps, status, duration, distance, and route point count.
- [x] Route DTO includes ordered route points with timestamp, coordinates, speed, heading, and source telemetry ID.
- [x] Repository contract exposes list, detail, and route query methods without EF dependencies.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice12\`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Application/Trips/*`

**Estimated scope:** Small.

## Task 2: Implement EF Trip Read Queries

**Description:** Implement the trip read repository methods with efficient projections over trips, route points, vehicles, vehicle groups, and drivers.

**Acceptance criteria:**

- [x] List queries apply organization, date, status, vehicle, driver, vehicle-group, and limit filters.
- [x] List projection does not load route point collections.
- [x] Detail query returns one authorized trip summary row by trip ID.
- [x] Route query returns ordered route points only for the selected trip.

**Verification:**

- [x] `dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --no-build`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Infrastructure/Trips/*`
- `tests/Fleety.Infrastructure.Tests/*`

**Estimated scope:** Medium.

## Task 3: Add Trip History Service

**Description:** Add an application service that applies current organization and vehicle-group access rules before returning trip list/detail/route data.

**Acceptance criteria:**

- [x] Organization scope is always taken from `ICurrentOrganizationContext`.
- [x] Restricted users are narrowed to accessible vehicle groups.
- [x] Detail and route reads return not-found/forbidden-safe results for unauthorized trips.
- [x] Service tests cover unrestricted and vehicle-group restricted users.

**Verification:**

- [x] `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --no-build`

**Dependencies:** Tasks 1-2.

**Files likely touched:**

- `src/Fleety.Application/Trips/*`
- `tests/Fleety.Application.Tests/Trips/*`

**Estimated scope:** Medium.

## Task 4: Add Trip API Endpoints

**Description:** Expose authenticated trip list, detail, and route endpoints from `Fleety.Web`.

**Acceptance criteria:**

- [x] `GET /api/trips` returns authorized filtered trip summaries.
- [x] `GET /api/trips/{tripId}` returns authorized trip detail or `404`.
- [x] `GET /api/trips/{tripId}/route` returns ordered route points or `404`.
- [x] Anonymous users are rejected.
- [x] Vehicle-group restricted users cannot read trips outside their groups.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --no-build`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Web/Api/*`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/*`

**Estimated scope:** Medium.

## Task 5: Add Trips UI Page

**Description:** Add a protected `/trips` Blazor page that shows trip history filters, a trip result list, and a selected trip route point detail area.

**Acceptance criteria:**

- [x] `/trips` is linked from main navigation.
- [x] Page supports date range, vehicle, driver, group, and status filters.
- [x] Results show start/end, vehicle, optional driver, status, duration, distance, and route point count.
- [x] Selecting a trip shows ordered route points and summary metrics.
- [x] Empty, loading, and error states are handled.

**Verification:**

- [x] UI smoke tests cover anonymous rejection and authenticated render.
- [ ] Manual browser check: `/trips` loads and filters can be changed without errors.

**Dependencies:** Task 4.

**Files likely touched:**

- `src/Fleety.Web/Components/Pages/Trips.razor`
- `src/Fleety.Web/Components/Layout/*`
- `src/Fleety.Web/wwwroot/app.css`
- `tests/Fleety.E2E.Tests/Ui/*`

**Estimated scope:** Medium.

## Task 6: Run Slice Verification

**Description:** Run the focused build/test commands and record any blockers.

**Acceptance criteria:**

- [x] Release build succeeds.
- [x] Application, Infrastructure, E2E focused tests, and full Release suite pass.
- [ ] Manual `/trips` smoke is attempted if the local app/browser environment allows it.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice12\`
- [x] Focused test commands from `tasks/slice-12-plan.md`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice12\`

**Dependencies:** Tasks 1-5.

**Files likely touched:** None expected beyond task/docs updates.

**Estimated scope:** Small.

## Task 7: Update Docs and Project Memory

**Description:** Update current-state docs and user-facing manual after trip history APIs/UI are implemented.

**Acceptance criteria:**

- [x] `context.md` records trip APIs/UI as implemented.
- [x] `docs/architecture-context.md` includes trip read service/API/UI shape.
- [x] `docs/next-iteration-context.md` points to recalculation/export or trip map polish as next scope.
- [x] `docs/user-manual.md` explains `/trips` and trip endpoints.
- [x] `tasks/slice-12-todo.md` records verification results.

**Verification:**

- [x] `rg -n "api/trips|/trips|Slice 12|trip" context.md docs tasks`

**Dependencies:** Task 6.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-12-todo.md`

**Estimated scope:** Small.

## Checkpoint: Trip History Visible

- [x] Authorized trip list/detail/route APIs exist.
- [x] `/trips` gives users a usable first trip history view.
- [x] Vehicle-group authorization is covered by tests.
- [x] Build and focused tests pass.
- [x] Next slice can add CSV export, recalculation, or map route polish.
