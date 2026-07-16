# Phase 0 Plan: Product and Architecture Foundation

## Review Findings

- Phase 0 in the main roadmap is directionally correct but too coarse for implementation.
- The frontend decision is inconsistent: the spec says Blazor and Razor Pages, while `context.md` still lists frontend stack as open.
- Required project context documents from `AGENTS.md` do not exist yet.
- The current task list mixes Phase 0 and Phase 1. Phase 0 needs its own task artifact before implementation starts.
- No Git repository exists in this workspace, so version-control steps are out of scope until a repository is initialized or provided.

## Objective

Create the minimum foundation required to start Phase 1 safely: documented decisions, solution skeleton, canonical commands, test skeleton, architecture context, and clear authorization conventions.

Phase 0 does not implement fleet features. It creates the technical and documentation baseline for Phase 1.

## Confirmed Decisions

- Product shape: web-based fleet management SaaS.
- Initial UI: Blazor and Razor Pages.
- Backend: ASP.NET Core.
- Realtime: SignalR.
- Database: PostgreSQL.
- Architecture style: modular monolith, not microservices.
- First product priority: live operational visibility.
- Telemetry ingestion sequence: HTTP first; MQTT deferred unless explicitly pulled forward.

## Decisions Still Needed

- Map provider: MapLibre/OpenStreetMap, Google Maps, Azure Maps, or other.
- Authentication provider: ASP.NET Core Identity, external OIDC, or hybrid.
- Telemetry storage for Phase 1: regular PostgreSQL tables or TimescaleDB from day one.
- Expected MVP scale: vehicles per organization, total organizations, telemetry interval.
- Retention periods: raw telemetry, normalized telemetry, audit logs.
- Local development database approach: Docker Compose PostgreSQL, existing local PostgreSQL, or another option.

## Deliverables

Phase 0 produces:

- `Fleety.slnx`.
- `src/Fleety.Domain`.
- `src/Fleety.Application`.
- `src/Fleety.Infrastructure`.
- `src/Fleety.Ingestion`.
- `src/Fleety.Processing`.
- `src/Fleety.Web`.
- Matching test projects under `tests/`.
- Canonical build, test, run, and migration commands.
- `docs/architecture-context.md`.
- `docs/functional-requirements.md`.
- `docs/product-decisions.md`.
- `docs/next-iteration-context.md`.
- Updated `context.md`.

## Architecture Shape

```text
Fleety.Web
  -> Fleety.Application
  -> Fleety.Infrastructure
  -> Fleety.Ingestion
  -> Fleety.Processing

Fleety.Ingestion
  -> Fleety.Application

Fleety.Processing
  -> Fleety.Application
  -> Fleety.Domain

Fleety.Infrastructure
  -> Fleety.Application
  -> Fleety.Domain

Fleety.Application
  -> Fleety.Domain

Fleety.Domain
  -> no Fleety project dependencies
```

Rules:

- Domain contains business rules and core types only.
- Application defines use cases, ports, authorization contracts, and DTO boundaries.
- Infrastructure implements persistence, external providers, and cross-cutting adapters.
- Ingestion handles protocol entry points and normalization.
- Processing handles latest state, trip, event, geofence, and alert rule processing over time.
- Web hosts UI, APIs, auth, SignalR, dependency injection, and app composition.

## Phase 0 Implementation Order

1. Resolve and document open decisions.
2. Create solution and source projects.
3. Create test projects and project references.
4. Add baseline commands and local development notes.
5. Add project context documents required by `AGENTS.md`.
6. Add minimal architecture guardrails and placeholder contracts.
7. Run build and tests.
8. Update `context.md` and prepare Phase 1 entry criteria.

## Verification Checkpoint

Phase 0 is complete only when:

- `dotnet restore Fleety.slnx` succeeds.
- `dotnet build Fleety.slnx --configuration Release --no-restore` succeeds.
- `dotnet test Fleety.slnx --configuration Release --no-build` succeeds.
- Required docs exist and match current decisions.
- `context.md` reflects the current product and technical state.
- Phase 1 open questions are explicit and not hidden in implementation assumptions.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Map provider decision is delayed | Phase 1 map UI may be reworked | Pick one provider before live tracking UI starts |
| Authentication provider changes after schema setup | User and role model rework | Decide in Phase 0 and record in `docs/product-decisions.md` |
| TimescaleDB is introduced too early | Extra setup cost before scale is proven | Start PostgreSQL-only unless measured load requires TimescaleDB |
| Project boundaries are unclear | Business rules leak into UI or persistence | Add dependency direction rules in architecture context |
| Phase 0 expands into feature work | Foundation delays and unclear acceptance | Keep Phase 0 limited to skeleton, docs, commands, and guardrails |

## Phase 1 Entry Criteria

Phase 1 can start when:

- Phase 0 verification passes.
- Map provider and auth provider are recorded.
- The local database approach is clear.
- The first vertical slice is selected: organization isolation plus vehicle/device/telemetry/live-state loop.
- The Phase 1 tasks are reviewed against actual project structure created in Phase 0.
