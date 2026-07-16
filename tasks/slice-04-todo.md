# Slice 04 Todo: Latest Vehicle State Projection

## Task 1: Add Vehicle State Domain Model

**Description:** Add the latest vehicle state model and status constants used by processing and later live tracking reads.

**Acceptance criteria:**

- [x] `LatestVehicleState` includes organization, vehicle, last telemetry record, status, coordinates, speed, heading, ignition, device timestamp, received timestamp, updated timestamp, and stale flag.
- [x] Status constants exist for moving, idle, stopped, offline, and unknown.
- [x] Creating latest state rejects invalid IDs, invalid coordinates, invalid timestamps, and empty status.
- [x] Updating latest state preserves organization and vehicle identity.

**Verification:**

- [x] Domain tests cover creation, update, and invalid values.
- [x] `dotnet test tests\Fleety.Domain.Tests\Fleety.Domain.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice04\`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `tests/Fleety.Domain.Tests/**`

**Estimated scope:** Medium.

## Task 2: Add Vehicle State Calculator

**Description:** Implement deterministic status calculation from accepted telemetry and processing options.

**Acceptance criteria:**

- [x] Moving status is returned when ignition is on and speed exceeds the moving threshold.
- [x] Idle status is returned when ignition is on and speed is at or below the moving threshold.
- [x] Stopped status is returned when ignition is off.
- [x] Unknown status is returned when telemetry is insufficient.
- [x] Offline status is returned when latest telemetry is older than offline timeout.

**Verification:**

- [x] Processing tests cover moving, idle, stopped, unknown, and offline.
- [ ] Processing tests cover configurable threshold and timeout.

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Processing/**`
- `tests/Fleety.Processing.Tests/**`

**Estimated scope:** Medium.

## Task 3: Add Latest State Repository Contract

**Description:** Define the application port for retrieving and saving latest vehicle state.

**Acceptance criteria:**

- [x] Repository contract can get state by organization/vehicle.
- [x] Repository contract can add new state.
- [x] Repository contract can list states by organization for later live APIs.
- [x] Repository contract can save changes.

**Verification:**

- [x] Application project builds.
- [x] Processing service tests can use an in-memory fake repository.

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Application/**`
- `tests/Fleety.Processing.Tests/**`

**Estimated scope:** Small.

## Task 4: Add Latest State Persistence and Migration

**Description:** Persist one latest state row per organization/vehicle in PostgreSQL.

**Acceptance criteria:**

- [x] `FleetyDbContext` maps `latest_vehicle_states` under the `fleety` schema.
- [x] Unique index enforces one state row per organization/vehicle.
- [x] Indexes support organization/status and organization/updated-time queries.
- [x] EF repository implements the latest state repository contract.
- [x] `AddLatestVehicleStates` migration exists.

**Verification:**

- [ ] Infrastructure tests cover EF mapping and DI registration.
- [x] `.\scripts\ef.ps1 migrations add AddLatestVehicleStates --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj --output-dir Persistence\Migrations`
- [x] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice04\`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/**`
- `src/Fleety.Infrastructure/**`
- `tests/Fleety.Infrastructure.Tests/**`

**Estimated scope:** Medium.

## Task 5: Add Latest State Processing Service

**Description:** Add the processing workflow that applies an accepted telemetry record to latest vehicle state.

**Acceptance criteria:**

- [x] First accepted telemetry for a vehicle creates latest state.
- [x] Newer telemetry updates latest state.
- [x] Older telemetry does not update latest state.
- [x] Reprocessing the same telemetry record is idempotent.
- [x] Offline evaluation can mark stale latest states offline without changing telemetry history.

**Verification:**

- [x] Processing tests cover create, update, out-of-order no-op, duplicate no-op, and offline evaluation.
- [x] `dotnet test tests\Fleety.Processing.Tests\Fleety.Processing.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice04\`

**Dependencies:** Tasks 2 and 3.

**Files likely touched:**

- `src/Fleety.Processing/**`
- `tests/Fleety.Processing.Tests/**`

**Estimated scope:** Medium.

## Task 6: Connect Ingestion to Latest State Processing

**Description:** Invoke latest state processing after accepted telemetry is persisted by HTTP ingestion.

**Acceptance criteria:**

- [x] Ingestion calls latest state processing only after telemetry is successfully added.
- [x] Duplicate idempotency conflicts do not process latest state.
- [ ] Processing failures return a deterministic server error and do not silently drop accepted telemetry.
- [x] The processing service receives the persisted telemetry record including its ID.

**Verification:**

- [x] Ingestion or E2E tests confirm accepted telemetry creates latest state.
- [x] Tests confirm duplicate idempotency does not process latest state again.

**Dependencies:** Task 5.

**Files likely touched:**

- `src/Fleety.Ingestion/**`
- `src/Fleety.Web/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 7: Add E2E Projection Coverage

**Description:** Prove the HTTP telemetry endpoint persists latest state through the real Web/Ingestion/Processing/Application seams.

**Acceptance criteria:**

- [x] Valid telemetry returns `202` and creates latest state.
- [ ] A newer telemetry point updates latest state coordinates/status.
- [x] An older telemetry point is stored but does not regress latest state.
- [x] Duplicate idempotency key does not change latest state.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice04\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice04\`

**Dependencies:** Task 6.

**Files likely touched:**

- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 8: Manual PostgreSQL Verification

**Description:** Verify latest state projection against the real local PostgreSQL database.

**Acceptance criteria:**

- [x] Local dev database has the latest state migration applied.
- [ ] Posting valid telemetry creates a `latest_vehicle_states` row.
- [ ] Posting newer telemetry updates the row.
- [ ] Posting older telemetry does not regress the row.
- [ ] Offline evaluation can mark stale state offline.

**Verification:**

- [ ] `docker compose up -d postgres`
- [x] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] Manual HTTP telemetry post completed.
- [ ] PostgreSQL query confirms latest state behavior.

Note: runtime HTTP telemetry returned `202 Accepted`; direct PostgreSQL row query was blocked by Docker pipe permissions after escalation was not approved.

**Dependencies:** Task 7.

**Files likely touched:**

- None expected beyond verification notes.

**Estimated scope:** Small.

## Task 9: Update Documentation and Task Tracking

**Description:** Update project memory and user-facing docs for latest vehicle state projection.

**Acceptance criteria:**

- [x] `context.md`, architecture context, and next-iteration context reflect latest state projection.
- [x] `tasks/phase-01-todo.md` marks latest vehicle state projection complete.
- [x] `docs/user-manual.md` notes that accepted telemetry updates the internal latest state projection, without documenting live map APIs yet.
- [x] Next target is live tracking APIs.

**Verification:**

- [x] Documentation is compact and current.
- [x] No stale "latest state not implemented" text remains.

**Dependencies:** Task 8.

**Files likely touched:**

- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-04-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 04 Complete

- [x] Latest vehicle state is persisted for accepted telemetry.
- [x] Moving, idle, stopped, offline, and unknown rules are tested.
- [x] Out-of-order telemetry does not regress state.
- [ ] PostgreSQL manual verification is complete.
- [x] Build and tests pass.
- [x] Project docs are current.
