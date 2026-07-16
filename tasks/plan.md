# Implementation Plan: Fleety MVP

## Overview

Build Fleety through vertical delivery phases, starting with a narrow live tracking loop and expanding into trips, geofences, alerts, reporting, maintenance basics, and release hardening. The detailed product and technical requirements are in `docs/fleety-mvp-spec.md`; the phase roadmap is in `docs/roadmap.md`.

## Architecture Decisions

- Use a modular .NET application with separate Domain, Application, Infrastructure, Ingestion, Processing, and Web projects.
- Use Blazor and Razor Pages for the initial web UI unless this is corrected before implementation.
- Use PostgreSQL as the first persistence layer.
- Use SignalR for real-time live tracking updates.
- Start with HTTP telemetry ingestion; add MQTT only after explicit phase approval.
- Enforce organization isolation and vehicle-group authorization on the server for every phase.

## Task List

### Phase 0: Product and Architecture Foundation

- [x] Confirm open architecture choices: map provider, authentication provider, telemetry storage, retention, expected scale.
- [x] Create solution and project structure.
- [x] Add baseline test projects and canonical commands.
- [x] Add architecture context and product decisions documents.
- [x] Follow detailed Phase 0 plan in `tasks/phase-00-plan.md`.
- [x] Execute detailed Phase 0 tasks in `tasks/phase-00-todo.md`.

### Checkpoint: Foundation

- [x] Solution builds.
- [x] Tests run.
- [x] Documents match current decisions.
- [ ] Phase 1 implementation is approved.

### Phase 1: Fleet Visibility MVP

- [ ] Follow detailed Phase 1 plan in `tasks/phase-01-plan.md`.
- [ ] Execute detailed Phase 1 tasks in `tasks/phase-01-todo.md`.
- [ ] Implement organization, user, roles, and vehicle-group foundation.
- [ ] Implement vehicle, driver, device, and assignment management.
- [ ] Implement HTTP telemetry ingestion and validation.
- [ ] Implement latest vehicle state projection and status rules.
- [ ] Implement SignalR live tracking delivery.
- [ ] Implement live tracking UI with map, markers, search, filters, detail panel, and recent trail.
- [ ] Add audit logging for administrative changes.

### Checkpoint: Live Tracking

- [ ] Valid telemetry updates the live map within five seconds under local test conditions.
- [ ] Duplicate telemetry is idempotent.
- [ ] Organization and vehicle-group isolation is verified through API, UI, and SignalR tests.

### Phase 2: Trips and Historical Activity

- [ ] Implement trip detection.
- [ ] Implement trip route persistence and queries.
- [ ] Implement trip list and trip detail UI.
- [ ] Implement trip recalculation with audit history.
- [ ] Implement trip and vehicle activity CSV exports.

### Checkpoint: Trips

- [ ] Trips are generated from telemetry.
- [ ] Temporary GPS gaps do not create duplicate trips.
- [ ] Trip exports respect permissions.

### Phase 3: Geofences and Operational Events

- [ ] Implement circular geofence management.
- [ ] Implement geofence display on live map.
- [ ] Implement geofence entry/exit detection.
- [ ] Implement event history and event filtering.
- [ ] Implement geofence event CSV export.

### Checkpoint: Events

- [ ] Boundary crossings create one event per crossing.
- [ ] GPS noise suppression is tested.
- [ ] Event visibility respects organization and vehicle-group permissions.

### Phase 4: Alerts and Exception Workflow

- [ ] Implement alert rules for overspeed, idle, offline, and geofence events.
- [ ] Implement alert suppression.
- [ ] Implement in-app alert list and detail.
- [ ] Implement acknowledge, assign, note, and resolve workflows.
- [ ] Implement alert exports and failure visibility.

### Checkpoint: Alerts

- [ ] Events create alerts according to rules.
- [ ] Duplicate alerts are suppressed.
- [ ] Alert workflow status changes are audited and test-covered.

### Phase 5: Dashboard, Reports, and Maintenance Basics

- [ ] Implement dashboard metrics and drill-through links.
- [ ] Implement maintenance plans and records.
- [ ] Implement maintenance due state from odometer and engine hours.
- [ ] Implement remaining MVP CSV exports.
- [ ] Implement report timezone behavior.

### Checkpoint: Reporting

- [ ] Dashboard metrics match source data.
- [ ] Reports respect permissions and timezone rules.
- [ ] Maintenance due and completion behavior is tested.

### Phase 6: Hardening and Release Readiness

- [ ] Add performance tests for 1,000 visible vehicles.
- [ ] Add telemetry-to-map latency measurement.
- [ ] Add rate limiting, processing retry visibility, and retention policies.
- [ ] Add observability dashboards and health checks.
- [ ] Complete security review and end-to-end MVP acceptance tests.

### Checkpoint: MVP Release

- [ ] All MVP acceptance scenarios pass.
- [ ] Performance targets are measured.
- [ ] Operational health signals exist.
- [ ] Release checklist is complete.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Map provider choice affects UI architecture and cost | Medium | Decide before Phase 1 live map implementation |
| Authentication provider choice affects user management | High | Decide in Phase 0 before schema and UI work |
| Telemetry volume exceeds simple PostgreSQL design | Medium | Start with clear interfaces and add TimescaleDB only when measured need appears |
| SignalR authorization leaks vehicle updates | High | Test group-scoped subscriptions early in Phase 1 |
| Trip detection edge cases delay delivery | Medium | Implement deterministic MVP rules first, then add recalculation/audit |
| Geofence GPS noise creates duplicate events | Medium | Include hysteresis/suppression tests in Phase 3 |

## Open Questions

- Which map provider should be used?
- Which authentication provider should be used?
- Should telemetry use PostgreSQL only for Phase 1?
- Should MQTT be delivered before or after Phase 1?
- What is the expected vehicles-per-organization and telemetry interval?
- What retention periods apply to raw telemetry, normalized telemetry, and audit logs?
