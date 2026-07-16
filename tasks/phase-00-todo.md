# Phase 0 Todo: Product and Architecture Foundation

## Task 1: Resolve Phase 0 Decisions

**Description:** Record the decisions that affect project setup and Phase 1 architecture.

**Acceptance criteria:**

- [x] Map provider is selected.
- [x] Authentication provider is selected.
- [x] Telemetry storage choice is selected for Phase 1.
- [x] Expected MVP scale is recorded.
- [x] Retention periods are recorded.
- [x] Local database approach is recorded.

**Verification:**

- [x] `docs/product-decisions.md` contains the selected decisions and rationale.
- [x] `docs/fleety-mvp-spec.md` open questions are updated or narrowed.
- [x] `context.md` no longer lists resolved choices as open.

**Dependencies:** None.

**Files likely touched:**

- `docs/product-decisions.md`
- `docs/fleety-mvp-spec.md`
- `context.md`

**Estimated scope:** Medium.

## Task 2: Create Solution Skeleton

**Description:** Create the .NET solution and source projects that define the modular monolith boundaries.

**Acceptance criteria:**

- [x] `Fleety.slnx` exists.
- [x] `src/Fleety.Domain` exists.
- [x] `src/Fleety.Application` exists.
- [x] `src/Fleety.Infrastructure` exists.
- [x] `src/Fleety.Ingestion` exists.
- [x] `src/Fleety.Processing` exists.
- [x] `src/Fleety.Web` exists.
- [x] Project references follow the dependency direction in `tasks/phase-00-plan.md`.

**Verification:**

- [x] `dotnet restore Fleety.slnx`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`

**Dependencies:** Task 1.

**Files likely touched:**

- `Fleety.slnx`
- `src/**`

**Estimated scope:** Medium.

## Task 3: Create Test Skeleton

**Description:** Add baseline test projects so every module has a place for verification from the start.

**Acceptance criteria:**

- [x] `tests/Fleety.Domain.Tests` exists.
- [x] `tests/Fleety.Application.Tests` exists.
- [x] `tests/Fleety.Infrastructure.Tests` exists.
- [x] `tests/Fleety.Ingestion.Tests` exists.
- [x] `tests/Fleety.Processing.Tests` exists.
- [x] `tests/Fleety.E2E.Tests` exists or is explicitly deferred with rationale.
- [x] Each test project has at least one smoke test.

**Verification:**

- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 2.

**Files likely touched:**

- `tests/**`
- `Fleety.slnx`

**Estimated scope:** Medium.

## Task 4: Add Canonical Commands and Local Development Notes

**Description:** Document the commands developers and agents should use for restore, build, test, run, and migrations.

**Acceptance criteria:**

- [x] Canonical commands are present in `docs/architecture-context.md`.
- [x] `docs/next-iteration-context.md` identifies Phase 1 as the next implementation focus.
- [x] Local database setup is documented at the level needed for Phase 1.

**Verification:**

- [x] Commands match actual project paths.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore` still succeeds.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build` still succeeds.

**Dependencies:** Task 2, Task 3.

**Files likely touched:**

- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/product-decisions.md`

**Estimated scope:** Small.

## Task 5: Add Architecture Context Documents

**Description:** Create the required compact docs from `AGENTS.md` so future work has stable project memory.

**Acceptance criteria:**

- [x] `docs/architecture-context.md` describes project structure, module responsibilities, dependency direction, persistence strategy, auth strategy, and canonical commands.
- [x] `docs/functional-requirements.md` summarizes MVP requirements by module.
- [x] `docs/product-decisions.md` records accepted Phase 0 decisions.
- [x] `docs/next-iteration-context.md` describes Phase 1 scope and non-goals.

**Verification:**

- [x] Manual review against `AGENTS.md`.
- [x] No doc contradicts `docs/fleety-mvp-spec.md`.

**Dependencies:** Task 1.

**Files likely touched:**

- `docs/architecture-context.md`
- `docs/functional-requirements.md`
- `docs/product-decisions.md`
- `docs/next-iteration-context.md`

**Estimated scope:** Medium.

## Task 6: Add Baseline Contracts and Guardrails

**Description:** Add minimal code placeholders that make module boundaries visible without implementing Phase 1 features.

**Acceptance criteria:**

- [x] Domain project has shared marker or namespace structure for future domain types.
- [x] Application project has placeholder contracts for current user/organization context.
- [x] Infrastructure project has placeholder composition hooks.
- [x] Web project has startup composition ready for module registration.
- [x] No fleet feature behavior is implemented beyond skeleton contracts.

**Verification:**

- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 2, Task 3.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `src/Fleety.Web/**`
- `tests/**`

**Estimated scope:** Medium.

## Task 7: Final Phase 0 Review

**Description:** Verify Phase 0 outputs and prepare Phase 1 handoff.

**Acceptance criteria:**

- [x] Build passes.
- [x] Tests pass.
- [x] Required docs exist.
- [x] `context.md` reflects current product and technical state.
- [x] Phase 1 entry criteria are listed with unresolved decisions called out.

**Verification:**

- [x] `dotnet restore Fleety.slnx`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`
- [x] Manual review of `docs/roadmap.md`, `tasks/phase-00-plan.md`, and `tasks/phase-00-todo.md`.

**Dependencies:** Task 1, Task 2, Task 3, Task 4, Task 5, Task 6.

**Files likely touched:**

- `context.md`
- `docs/next-iteration-context.md`
- `tasks/phase-00-plan.md`
- `tasks/phase-00-todo.md`

**Estimated scope:** Small.
