# Fleety MVP Todo

## Phase 0: Product and Architecture Foundation

- [ ] Task: Confirm Phase 0 architecture choices
  - Acceptance: Map provider, authentication provider, telemetry storage, MQTT timing, retention, and expected scale are recorded in `docs/product-decisions.md`.
  - Verify: Review `docs/product-decisions.md` and update `docs/fleety-mvp-spec.md` open questions.
  - Files: `docs/product-decisions.md`, `docs/fleety-mvp-spec.md`, `context.md`

- [ ] Task: Create .NET solution skeleton
  - Acceptance: `Fleety.slnx` exists with Domain, Application, Infrastructure, Ingestion, Processing, and Web projects.
  - Verify: `dotnet build Fleety.slnx`
  - Files: `Fleety.slnx`, `src/**`

- [ ] Task: Create baseline test skeleton
  - Acceptance: Test projects exist for Domain, Application, Infrastructure, Ingestion, Processing, and E2E placeholders.
  - Verify: `dotnet test Fleety.slnx`
  - Files: `tests/**`, `Fleety.slnx`

- [ ] Task: Add architecture context documents
  - Acceptance: Compact architecture, functional requirements, product decisions, and next-iteration context docs exist.
  - Verify: Manual review against `AGENTS.md`.
  - Files: `docs/architecture-context.md`, `docs/functional-requirements.md`, `docs/product-decisions.md`, `docs/next-iteration-context.md`

## Phase 1: Fleet Visibility MVP

- [ ] Task: Implement tenant and authorization foundation
  - Acceptance: Organization-scoped user, role, and vehicle-group access model exists.
  - Verify: Unit and integration tests for organization isolation and group-scoped access.
  - Files: `src/Fleety.Domain`, `src/Fleety.Application`, `src/Fleety.Infrastructure`, `tests/**`

- [ ] Task: Implement vehicle, driver, and device management
  - Acceptance: Users can create/list/edit/archive vehicles, manage drivers, register devices, and assign devices/drivers to vehicles.
  - Verify: API integration tests and basic UI checks.
  - Files: `src/Fleety.Domain`, `src/Fleety.Application`, `src/Fleety.Infrastructure`, `src/Fleety.Web`, `tests/**`

- [ ] Task: Implement HTTP telemetry ingestion
  - Acceptance: Authenticated devices can submit valid telemetry; invalid, unauthorized, inactive, and duplicate messages are handled correctly.
  - Verify: Ingestion integration tests for `202`, `400`, `401`, `403`, `409`, `422`, and idempotency.
  - Files: `src/Fleety.Ingestion`, `src/Fleety.Processing`, `src/Fleety.Infrastructure`, `tests/**`

- [ ] Task: Implement latest vehicle state
  - Acceptance: Accepted telemetry updates latest vehicle state without regressing on out-of-order messages.
  - Verify: Processing tests for moving, idle, stopped, offline, unknown, stale, duplicate, and out-of-order cases.
  - Files: `src/Fleety.Domain`, `src/Fleety.Processing`, `src/Fleety.Infrastructure`, `tests/**`

- [ ] Task: Implement live tracking delivery and UI
  - Acceptance: Authorized dispatchers see live vehicles on a map with realtime marker updates, status styling, search, filters, selected vehicle details, and recent trail.
  - Verify: SignalR integration tests and manual/browser check of telemetry-to-map update.
  - Files: `src/Fleety.Web`, `src/Fleety.Application`, `src/Fleety.Infrastructure`, `tests/**`

- [ ] Task: Implement administrative audit logging
  - Acceptance: Organization/user/vehicle/driver/device/assignment changes write audit records.
  - Verify: Integration tests confirm audit records for representative changes.
  - Files: `src/Fleety.Domain`, `src/Fleety.Application`, `src/Fleety.Infrastructure`, `tests/**`

## Later Phases

- [ ] Phase 2: Trips and historical activity.
- [ ] Phase 3: Geofences and operational events.
- [ ] Phase 4: Alerts and exception workflow.
- [x] Phase 5: Dashboard, reports, and maintenance basics.
- [x] Phase 6: Hardening and release readiness compressed alpha-readiness pass.
