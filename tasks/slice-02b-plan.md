# Slice 02B Plan: Schema Path and Driver Registry

## Objective

Finish the vehicle-registry checkpoint against PostgreSQL and then add the driver registry needed before assignment workflows. This sub-slice makes schema evolution repeatable so newly added fleet tables can be verified locally without resetting the database by hand.

## Current Entry State

- Slice 02A development bootstrap/sign-in is complete and manually verified against PostgreSQL.
- Vehicle groups are implemented and manually verified.
- Vehicle registry backend is implemented with domain model, EF mapping, repository/application service, authenticated `/api/vehicles` endpoints, and automated tests.
- Manual vehicle verification is pending because the current local database was created before the `vehicles` table existed.
- Driver registry has not started.

## Scope

Included:

- Add a repeatable EF Core schema update path for local development.
- Verify `/api/vehicles` create/detail/update/archive manually against PostgreSQL.
- Add driver domain, persistence mapping, repository/application service, and authenticated APIs.
- Cover driver organization scoping, status transitions, archive behavior, and invalid updates with focused tests.
- Update project memory and task checklists after the checkpoint.

Excluded:

- Driver UI pages.
- Driver-to-vehicle assignment workflow.
- Device registry.
- Audit logging.
- Telemetry ingestion.
- Production user-management/account pages.

## Architecture Decisions

- Use EF Core migrations as the canonical schema evolution path instead of relying on `EnsureCreated` after schema changes.
- Development bootstrap should apply migrations before seeding and must not use `EnsureCreated` for evolving databases.
- Keep driver behavior in the same pattern as vehicles and vehicle groups: domain rules in `Fleety.Domain`, use-case/service contracts in `Fleety.Application`, EF repository in `Fleety.Infrastructure`, thin Minimal API endpoints in `Fleety.Web`.
- Driver archive should remove drivers from active lists by default, while suspended drivers remain visible as active registry records with distinct status.
- Assignment-specific restrictions, such as preventing suspended drivers from receiving assignments, belong in the future assignment workflow.

## Dependency Graph

```text
Schema evolution path
  -> PostgreSQL vehicle verification
      -> Driver domain and EF mapping
          -> Driver application service/repository
              -> Driver APIs and tests
                  -> Context/task updates
```

Schema evolution should happen before more registry tables are added so manual verification does not repeatedly block on stale local database state.

## Implementation Slices

### 1. EF Core Migration Path

Add the tooling/configuration needed to create and apply EF Core migrations for `FleetyDbContext`.

Checkpoint:

- A migration captures organizations, Identity tables, vehicle groups, and vehicles.
- `dotnet ef database update` or the repo-local equivalent updates the local PostgreSQL database.

### 2. Vehicle Manual Verification

Use the development bootstrap/sign-in flow and PostgreSQL to verify vehicle create, detail, update, archive, and active-list behavior.

Checkpoint:

- Vehicle can be created in a verified vehicle group.
- Vehicle detail and update work.
- Archived vehicle no longer appears in active list.

### 3. Driver Registry Backend

Add driver domain, EF mapping, repository/application service, and authenticated endpoints.

Checkpoint:

- Drivers can be created, listed, detailed, updated, archived, and suspended through APIs.
- Active lists exclude archived drivers but include suspended drivers with distinct status.

### 4. Final Verification and Context Update

Run build/tests, optionally manually verify drivers against PostgreSQL, and update project memory.

Checkpoint:

- Build and tests pass.
- Slice 02B artifacts reflect completed and deferred work.
- Next target is tracking device registry.

## Verification Strategy

Run after each implementation task:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore
dotnet test Fleety.slnx --configuration Release --no-build
```

Manual PostgreSQL verification:

```powershell
docker compose up -d postgres
dotnet ef database update --project src/Fleety.Infrastructure/Fleety.Infrastructure.csproj --startup-project src/Fleety.Web/Fleety.Web.csproj
dotnet run --project src/Fleety.Web/Fleety.Web.csproj --no-restore --urls http://127.0.0.1:5128
```

Manual flow:

1. `POST /dev/bootstrap`.
2. `POST /dev/sign-in` with the development admin.
3. Confirm `/api/me` works.
4. Confirm an existing or new vehicle group exists.
5. Create a vehicle through `/api/vehicles`.
6. Read vehicle detail.
7. Update vehicle details.
8. Archive vehicle.
9. Confirm archived vehicle is absent from active `/api/vehicles`.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Existing database was created with `EnsureCreated` and may not have migration history | Medium | Be ready to reset local dev DB volume once when introducing migrations, and document that as a development-only reset. |
| EF migration tooling is not available locally | Medium | Add or use a repo-local `dotnet-ef` tool manifest if needed. |
| Driver status rules bleed into assignment logic too early | Medium | Keep driver registry limited to status representation; enforce assignment eligibility later. |
| API patterns drift from vehicles/groups | Low | Mirror vehicle service/repository/endpoint structure. |

## Open Questions

- Should development bootstrap eventually apply migrations automatically on startup, or should schema updates stay explicit?
- Should archived driver detail remain readable by ID for audit/debug purposes, or should archived drivers return not found like archived vehicles?
- Should driver license number be unique per organization in this slice, or deferred until requirements demand it?
