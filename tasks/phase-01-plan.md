# Phase 1 Plan: Fleet Visibility MVP

## Objective

Deliver the first working Fleety product loop: an authorized user can manage fleet assets, an authenticated device can submit HTTP telemetry, the system calculates latest vehicle state, and a dispatcher can see authorized vehicles update on a live map.

Phase 1 intentionally excludes trips, geofences, alerts, full dashboard, CSV exports, MQTT, TimescaleDB, Redis, Orleans, and message-broker infrastructure.

## Architecture Decisions

- Use the existing `Fleety.slnx` and Phase 0 project boundaries.
- Use ASP.NET Core Identity for initial user authentication.
- Use PostgreSQL with EF Core for Phase 1 persistence.
- Keep telemetry in PostgreSQL tables for Phase 1.
- Use HTTP telemetry ingestion first.
- Use SignalR for live vehicle state updates.
- Use MapLibre/OpenStreetMap-compatible tiles for the first map UI.
- Keep organization isolation and vehicle-group authorization server-side.

## Dependency Graph

```text
EF Core/PostgreSQL setup
  -> Identity + organization context
      -> vehicle groups
          -> vehicles, drivers, devices
              -> driver/device assignments
                  -> HTTP telemetry ingestion
                      -> normalized telemetry persistence
                          -> latest vehicle state projection
                              -> live tracking queries
                                  -> SignalR hub
                                      -> Blazor live map UI
```

## Vertical Slices

### Slice 1: Tenant Access Foundation

Goal: make organization isolation concrete before adding tenant-owned fleet data.

Includes:

- EF Core context setup.
- ASP.NET Core Identity baseline.
- Organization entity and current organization context.
- Role and vehicle-group authorization conventions.
- Seed or development bootstrap path for one organization/admin user.

Checkpoint:

- Build and tests pass.
- Organization-scoped query tests exist.
- A developer can run the web app and reach the shell.

### Slice 2: Fleet Asset Registry

Goal: manage the minimum entities required before telemetry can be accepted.

Includes:

- Vehicle groups.
- Vehicles.
- Drivers.
- Tracking devices.
- Driver-to-vehicle assignments.
- Device-to-vehicle assignments.
- Audit records for administrative changes.

Checkpoint:

- API integration tests prove uniqueness and assignment rules.
- UI pages allow basic create/list/edit flows.
- Archived vehicles are excluded from active views.

### Slice 3: Telemetry Ingestion and Processing

Goal: accept telemetry and produce latest vehicle state.

Includes:

- Device-key authentication.
- HTTP telemetry endpoint.
- Validation and idempotency.
- Normalized telemetry persistence.
- Latest vehicle state projection.
- Moving, stopped, idle, offline, and unknown rules.

Checkpoint:

- Duplicate telemetry does not duplicate processing effects.
- Out-of-order telemetry does not regress latest state.
- Status rule tests cover Phase 1 statuses.

### Slice 4: Live Tracking Delivery

Goal: expose latest vehicle state to authorized clients.

Includes:

- Live vehicle query API.
- Vehicle detail API.
- Recent trail API.
- SignalR live tracking hub.
- Organization and vehicle-group scoped hub subscriptions.

Checkpoint:

- Unauthorized users cannot receive other groups' vehicle updates.
- A valid telemetry post produces a SignalR update.

### Slice 5: Dispatcher Live Map

Goal: provide the visible Phase 1 user experience.

Includes:

- Blazor live tracking page.
- MapLibre map surface.
- Vehicle markers with status styles.
- Search and filters.
- Selected vehicle detail panel.
- Recent trail rendering.
- Basic latency/manual verification path.

Checkpoint:

- Dispatcher can see authorized vehicles on a map.
- New telemetry updates the map without refresh.
- Search/filter/detail flows work for seeded local data.

## Verification Strategy

Run after each slice:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore
dotnet test Fleety.slnx --configuration Release --no-build
```

Run manually when UI changes:

```powershell
dotnet run --project src/Fleety.Web/Fleety.Web.csproj --urls http://127.0.0.1:5128
```

Expected Phase 1 end-to-end verification:

1. Start the app locally.
2. Sign in as a seeded organization admin/dispatcher.
3. Create a vehicle group, vehicle, driver, and device.
4. Assign the driver and device to the vehicle.
5. POST valid telemetry to `/api/ingestion/http/telemetry`.
6. Confirm latest vehicle state changes.
7. Confirm the live map updates without refresh.
8. Confirm a user outside the vehicle group cannot see the vehicle through API, UI, or SignalR.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Identity setup expands scope | High | Keep Phase 1 to local user auth, roles, and org context; defer external OIDC |
| EF Core package/tooling requires network | Medium | Restore with approved NuGet access; avoid extra dependencies beyond required EF/Npgsql/Identity |
| Authorization leaks through SignalR | High | Build hub subscription authorization tests before live map polish |
| MapLibre integration adds JS complexity | Medium | Wrap only the minimal map operations needed for markers and trails |
| Telemetry processing grows into trip/event scope | Medium | Persist telemetry and latest state only; defer trips/events/alerts |
| PostgreSQL local setup is missing | Medium | Add Docker Compose or documented local database before migrations are required |

## Phase 1 Exit Criteria

- Organization and vehicle-group isolation is enforced in APIs, queries, UI, and SignalR.
- Users can manage vehicle groups, vehicles, drivers, devices, and assignments.
- Device-authenticated HTTP telemetry is accepted, validated, persisted, and idempotent.
- Latest vehicle state is calculated without regressing on out-of-order telemetry.
- Moving, stopped, idle, offline, and unknown states are covered by tests.
- Dispatchers can view authorized vehicles on a live map.
- Live vehicle updates arrive without manual refresh.
- Build and tests pass.

## Open Questions

- Should Phase 1 include Docker Compose PostgreSQL immediately, or use developer-provided PostgreSQL connection strings first?
- Should Phase 1 include a minimal seed UI, command-line seed, or automatic development bootstrap for the first organization/admin user?
- Should live map tiles use public OpenStreetMap tiles for local development only, with production tile provider deferred?
