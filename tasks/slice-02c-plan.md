# Slice 02C Plan: Tracking Device Registry

## Objective

Add the tracking device registry needed before telemetry ingestion and device-to-vehicle assignments. This slice introduces device records, one-time device secret generation, secret hashing, status management, and authenticated management APIs while keeping raw telemetry ingestion out of scope.

## Current Entry State

- EF Core migrations are the canonical schema path and can be run with `scripts/ef.ps1`.
- Vehicle groups, vehicles, and drivers are implemented with domain models, EF mappings, application services, repositories, APIs, migrations, automated tests, and PostgreSQL manual verification.
- Development bootstrap/sign-in works and applies migrations before seeding.
- Device registry has not started.

## Scope

Included:

- Tracking device domain model and statuses.
- EF mapping, repository, and migration.
- Application contracts/service for create, list, detail, status update, and secret rotation.
- Secret hashing and one-time plaintext secret return on create/rotate only.
- Authenticated `/api/devices` management endpoints.
- Tests for organization scoping, active external-device uniqueness, secret behavior, status transitions, and endpoint auth.
- PostgreSQL manual verification.
- Updates to project memory, task files, and `docs/user-manual.md`.

Excluded:

- Device-to-vehicle assignment.
- Device authentication middleware for telemetry.
- HTTP telemetry ingestion.
- MQTT.
- Device UI pages.
- Audit logging.

## Architecture Decisions

- Devices are organization-owned fleet assets, not user identities.
- External device IDs are unique per organization for active devices.
- Plaintext secrets must never be persisted and must only be returned in create/rotate responses.
- Store device secret hashes in Infrastructure/Application-facing workflows without introducing raw protocol concerns into domain entities.
- Use the same layered pattern as vehicles and drivers:
  - Domain owns core invariants and statuses.
  - Application owns workflows and DTOs.
  - Infrastructure owns EF persistence and hashing adapter if needed.
  - Web owns thin authenticated endpoints.
- Keep assignment fields out of the initial device registry unless needed by future assignment workflows.

## Dependency Graph

```text
Device domain and statuses
  -> Secret hash abstraction
      -> EF mapping and repository
          -> Application service/contracts
              -> Device APIs and tests
                  -> Migration and PostgreSQL verification
                      -> Context/user-manual updates
```

## Implementation Slices

### 1. Device Domain and Hashing Boundary

Add tracking device identity, statuses, and secret-hash handling boundary.

Checkpoint:

- Domain tests cover construction, status changes, archive/deactivate behavior, and secret-hash replacement.
- No plaintext secret is stored on the entity.

### 2. Persistence and Migration

Map tracking devices in `FleetyDbContext`, add repository implementation, register it in DI, and generate a migration.

Checkpoint:

- EF mapping tests pass.
- Migration creates the device table and indexes.
- PostgreSQL database updates cleanly.

### 3. Application Service

Add DTOs and workflows for device create, list, detail, status update, and secret rotation.

Checkpoint:

- Create returns a one-time plaintext secret and DTO.
- List excludes archived/inactive-as-defined devices according to accepted status rules.
- Duplicate active external device IDs conflict within an organization.

### 4. Device APIs

Expose authenticated device management endpoints.

Checkpoint:

- APIs reject anonymous callers.
- Organization scoping is covered.
- Secret rotation returns plaintext once and persists only hash.

### 5. Manual Verification and Docs

Verify against PostgreSQL and update current project docs.

Checkpoint:

- Device can be created, listed, viewed, status-updated, and rotated locally.
- `docs/user-manual.md`, `context.md`, architecture context, next-iteration context, and task files are current.

## Verification Strategy

Run after implementation batches:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore
dotnet test Fleety.slnx --configuration Release --no-build
```

Migration commands:

```powershell
.\scripts\ef.ps1 migrations add AddTrackingDevices --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj --output-dir Persistence\Migrations
.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj
```

Manual flow:

1. Start PostgreSQL.
2. Apply migrations.
3. Run web app in Development.
4. Bootstrap and sign in as the local admin.
5. Create a tracking device and capture the returned one-time secret.
6. List devices and confirm the device appears without plaintext secret.
7. Fetch device detail and confirm no plaintext secret is returned.
8. Update device status.
9. Rotate secret and confirm a new one-time plaintext secret is returned.
10. Confirm duplicate active external device ID is rejected.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Plaintext device secret leaks in DTOs or audit/docs | High | Use separate create/rotate response DTOs and tests asserting ordinary DTOs omit plaintext. |
| Hashing abstraction becomes overbuilt | Medium | Start with a small application-facing service, not a general crypto framework. |
| Device status semantics conflict with later telemetry auth | Medium | Keep statuses minimal: Active, Inactive, Archived; telemetry auth can enforce Active later. |
| Assignment data is added too early | Medium | Keep assignment out of registry; add assignment history in the next slice. |
| Duplicate external ID uniqueness misses archived behavior | Medium | Test active uniqueness and archived/inactive allowances explicitly. |

## Open Questions

- Should inactive devices free the external device ID for reuse, or only archived devices?
- Should generated secrets have a fixed prefix for operator recognition?
- Should protocol be free text initially or constrained to known values such as `HttpJson` and `Mqtt`?
