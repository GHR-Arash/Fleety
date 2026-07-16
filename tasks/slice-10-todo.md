# Slice 10 Todo: Final Phase 1 Verification and Documentation

## Task 1: Run Final Restore

**Description:** Restore the solution from the current final Phase 1 state.

**Acceptance criteria:**

- [x] Restore succeeds with the normal command, or a retry command is recorded with the reason.
- [x] No package or source issue is left ambiguous.

**Verification:**

- [x] `dotnet restore Fleety.slnx`

**Dependencies:** None.

**Files likely touched:** None.

**Estimated scope:** Small.

## Task 2: Run Final Build and Test Suite

**Description:** Build and test the whole solution with a final Phase 1 output path.

**Acceptance criteria:**

- [x] Release build succeeds.
- [x] Full solution tests pass.
- [x] Test counts and output path are recorded in project memory.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-phase01-final\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-phase01-final\`

**Dependencies:** Task 1.

**Files likely touched:** None.

**Estimated scope:** Small.

## Task 3: Verify Local Database Migration Path

**Description:** Confirm local PostgreSQL can start and the current migrations apply.

**Acceptance criteria:**

- [x] PostgreSQL container starts or an environment blocker is recorded.
- [x] EF migrations apply successfully or the exact failure is recorded.
- [x] No schema drift/migration uncertainty remains for Phase 1.

**Verification:**

- [x] `docker compose up -d postgres`
- [x] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`

**Dependencies:** Task 2.

**Files likely touched:** None expected.

**Estimated scope:** Small.

## Task 4: Attempt Runtime Live Visibility Flow

**Description:** Attempt the full local flow from app startup through telemetry ingestion and live visibility.

**Acceptance criteria:**

- [x] Web app starts on a local port.
- [x] Development bootstrap/sign-in is attempted.
- [x] `/live` is checked after sign-in if the environment allows it.
- [ ] Telemetry post and live API reads are checked if credentials/test data are available.
- [ ] Browser live map/update behavior is checked if signed-in browser verification works.
- [x] Any blocker is concrete, reproducible, and documented.

**Verification:**

- [x] Protected route unauthenticated behavior is checked.
- [x] Signed-in `/live` manual check succeeds or records blocker.
- [ ] Telemetry-to-live-state check succeeds or records blocker.

Note: Development bootstrap and sign-in work, and signed-in `/live` returns `200 OK`. Curl sees Blazor assets/import maps but does not execute browser JavaScript, so visual MapLibre tile rendering, marker movement, and telemetry-to-map browser behavior remain interactive-browser checks.

**Dependencies:** Task 3.

**Files likely touched:** None expected beyond docs.

**Estimated scope:** Medium.

## Task 5: Audit Automated Isolation Coverage

**Description:** Summarize the automated evidence for organization and vehicle-group isolation across Phase 1.

**Acceptance criteria:**

- [x] Registry/API organization isolation coverage is identified.
- [x] Live tracking API vehicle-group isolation coverage is identified.
- [x] SignalR hub authorization coverage is identified.
- [x] Any remaining isolation risk is documented.

**Verification:**

- [x] Relevant tests are named in `context.md` or `docs/next-iteration-context.md`.

**Dependencies:** Task 2.

**Files likely touched:**

- `context.md`
- `docs/next-iteration-context.md`

**Estimated scope:** Small.

## Task 6: Update Phase 1 Documentation

**Description:** Make project memory and user-facing docs reflect the actual final Phase 1 state.

**Acceptance criteria:**

- [x] `context.md` summarizes Phase 1 current truth, final verification, and known limitations.
- [x] `docs/architecture-context.md` has current canonical commands and architecture notes.
- [x] `docs/user-manual.md` reflects current live map/realtime behavior and local setup caveats.
- [x] Obsolete "next target is SignalR/map" wording is removed from current-state docs.

**Verification:**

- [x] `rg` scan finds no stale current-state statements contradicted by Slice 09.

**Dependencies:** Tasks 2-5.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/user-manual.md`

**Estimated scope:** Small.

## Task 7: Prepare Phase 2 Entry Context

**Description:** Update the next-iteration context so the next planning session can start Phase 2 cleanly.

**Acceptance criteria:**

- [x] `docs/next-iteration-context.md` identifies Phase 2 as the next focus.
- [x] Phase 2 starting scope names trip detection, route point storage, trip listing, and trip detail.
- [x] Phase 1 limitations and manual verification caveats are concise.
- [x] `tasks/phase-01-todo.md` marks Task 16 and the Phase 1 checkpoint accurately.

**Verification:**

- [x] `docs/next-iteration-context.md` no longer points at Phase 1 implementation work as the next focus.
- [x] `tasks/phase-01-todo.md` has an accurate Phase 1 checkpoint.

**Dependencies:** Task 6.

**Files likely touched:**

- `docs/next-iteration-context.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-10-todo.md`

**Estimated scope:** Small.

## Checkpoint: Phase 1 Closed

- [x] Final restore/build/test results recorded.
- [x] Local migration/runtime verification attempted.
- [x] Known manual blockers documented.
- [x] Phase 1 checkpoint is accurate.
- [x] Phase 2 entry context is ready.
