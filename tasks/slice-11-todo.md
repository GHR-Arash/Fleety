# Slice 11 Todo: Trip Detection Foundation

## Task 1: Add Trip Domain Model

**Description:** Add domain entities/value objects for trips and trip route points with lifecycle behavior for starting, appending route points, and ending a trip.

**Acceptance criteria:**

- [x] Trip stores organization, vehicle, optional driver, start/end telemetry IDs, start/end timestamps, lifecycle status, and summary metrics.
- [x] Route points store source telemetry ID, timestamp, latitude, longitude, speed, and ordering metadata.
- [x] Domain behavior prevents duplicate route points for the same telemetry record.

**Verification:**

- [x] `dotnet test tests\Fleety.Domain.Tests\Fleety.Domain.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice11\`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Domain/Trips/*`
- `tests/Fleety.Domain.Tests/Trips/*`

**Estimated scope:** Medium.

## Task 2: Add Trip Application Contracts

**Description:** Define repository and processing contracts needed to find an active trip, persist trip changes, and append route points from telemetry processing.

**Acceptance criteria:**

- [x] Application contracts expose active-trip lookup by organization and vehicle.
- [x] Contracts support adding trips and saving route point changes.
- [x] Contracts do not expose EF Core or web concerns.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice11\`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Application/Trips/*`
- `src/Fleety.Application/Telemetry/*`

**Estimated scope:** Small.

## Task 3: Add EF Persistence and Migration

**Description:** Map trips and route points in `FleetyDbContext`, implement repositories, and create the `AddTrips` migration.

**Acceptance criteria:**

- [x] Trips and route points are mapped to the `fleety` schema.
- [x] Required indexes support organization/vehicle/date lookup and active-trip lookup.
- [x] Route points are unique per trip/source telemetry record.
- [x] Migration applies cleanly to local PostgreSQL.

**Verification:**

- [x] `.\scripts\ef.ps1 migrations add AddTrips --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj --output-dir Persistence\Migrations`
- [x] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] `dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice11\`

**Dependencies:** Tasks 1-2.

**Files likely touched:**

- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/*`
- `src/Fleety.Infrastructure/Trips/*`
- `src/Fleety.Infrastructure/Composition/ServiceCollectionExtensions.cs`
- `tests/Fleety.Infrastructure.Tests/*`

**Estimated scope:** Medium.

## Task 4: Implement Online Trip Processor

**Description:** Add a processing service that consumes accepted telemetry and creates, updates, or closes the current active trip for that vehicle.

**Acceptance criteria:**

- [x] Moving telemetry starts a trip when none is active.
- [x] Valid coordinate telemetry appends route points to an active trip.
- [x] Stopped/idle telemetry beyond the configured stop duration closes the trip.
- [x] Duplicate and out-of-order telemetry do not duplicate or regress trip state.

**Verification:**

- [x] `dotnet test tests\Fleety.Processing.Tests\Fleety.Processing.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice11\`

**Dependencies:** Tasks 1-3.

**Files likely touched:**

- `src/Fleety.Processing/Trips/*`
- `tests/Fleety.Processing.Tests/Trips/*`

**Estimated scope:** Medium.

## Task 5: Hook Trip Processing Into Telemetry Ingestion

**Description:** Invoke trip processing after accepted telemetry is persisted and latest state is updated, without changing the HTTP ingestion contract.

**Acceptance criteria:**

- [x] Accepted telemetry invokes the trip processor exactly once.
- [x] Rejected or duplicate telemetry does not create duplicate trip effects.
- [x] Existing latest-state and SignalR behavior remains unchanged.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice11\`

**Dependencies:** Task 4.

**Files likely touched:**

- `src/Fleety.Ingestion/Http/HttpTelemetryIngestionService.cs`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/Api/HttpTelemetryIngestionEndpointTests.cs`

**Estimated scope:** Medium.

## Task 6: Run Slice Verification

**Description:** Run the focused build/test commands and record any environment blockers precisely.

**Acceptance criteria:**

- [x] Release build succeeds.
- [x] Domain, Processing, Infrastructure, and E2E focused tests pass.
- [x] Local migration path is attempted and result is recorded.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice11\`
- [x] Focused test commands from `tasks/slice-11-plan.md`

**Dependencies:** Tasks 1-5.

**Files likely touched:** None expected beyond task/docs updates.

**Estimated scope:** Small.

## Task 7: Update Project Memory and User Manual

**Description:** Update current-state docs after trip detection foundation is implemented.

**Acceptance criteria:**

- [x] `context.md` states whether trip detection foundation is implemented.
- [x] `docs/architecture-context.md` includes new trip persistence/processing shape.
- [x] `docs/next-iteration-context.md` points the next slice at trip read APIs/UI.
- [x] `docs/user-manual.md` notes current trip capability or that trips remain internal until APIs/UI land.

**Verification:**

- [x] `rg -n "trip|Phase 2|Slice 11" context.md docs tasks`

**Dependencies:** Task 6.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-11-todo.md`

**Estimated scope:** Small.

## Checkpoint: Trip Detection Foundation Complete

- [x] Trips and route points are persisted.
- [x] Accepted telemetry drives online trip state.
- [x] Duplicate/out-of-order telemetry behavior is covered.
- [x] Build and focused tests pass.
- [x] Next slice can add trip list/detail APIs and UI without reworking the write model.
