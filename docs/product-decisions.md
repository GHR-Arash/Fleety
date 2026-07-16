# Product Decisions

## Accepted Decisions

- UI stack: Blazor and Razor Pages hosted by `Fleety.Web`.
- Architecture: modular monolith with Domain, Application, Infrastructure, Ingestion, Processing, and Web projects.
- Backend runtime: .NET 10 in this workspace, satisfying the spec requirement of .NET 8 or later.
- Solution format: `Fleety.slnx`, produced by the installed .NET 10 SDK.
- Realtime delivery: ASP.NET Core SignalR.
- Phase 1 ingestion: HTTP telemetry ingestion first.
- MQTT: deferred until after the live tracking loop is proven, unless explicitly pulled forward.
- Phase 1 telemetry storage: PostgreSQL tables first; TimescaleDB remains a later optimization.
- Local development database: Docker Compose PostgreSQL via `compose.yml`.
- First map provider: MapLibre with OpenStreetMap-compatible tiles.
- Initial authentication provider: ASP.NET Core Identity, with room for external OIDC later.
- Expected MVP pilot scale: up to 1,000 visible vehicles per organization and telemetry intervals around 15-30 seconds per active vehicle.
- Retention defaults: raw telemetry 30 days, normalized telemetry 13 months, audit logs 7 years.

## Rejected or Deferred

- Microservices are deferred until measured scale requires independent deployment boundaries.
- TimescaleDB is deferred until telemetry query volume justifies the extension.
- Redis is deferred until latest-state cache pressure is measured.
- Orleans is deferred until per-vehicle distributed processing is justified.
- MQTT is deferred from Phase 1 to keep the first ingestion path focused.
- Advanced polygon geofence editing capabilities such as drag handles, snapping, undo stacks, and GeoJSON import/export are deferred from MVP.
- Driver mobile app, route optimization, billing, AI recommendations, and predictive maintenance remain post-MVP.

## Open Decisions

- Production hosting provider.
- Production tile provider and commercial map usage terms.
- External OIDC providers, if any.
- Exact backup, restore, and retention enforcement jobs.
