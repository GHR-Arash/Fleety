# Phase 5 Plan: Dashboard, Reports, and Maintenance Basics

## Objective

Deliver fleet-manager and maintenance-manager visibility beyond live operations: a dashboard with trusted summary metrics, drill-through links to source workflows, basic maintenance planning/records, vehicle unavailable state during service, and CSV exports for MVP operational reports.

## Current Baseline

- Live tracking, trips, reports preview, geofences, alerts, alert rules, in-app notifications, and user/organization administration exist.
- Existing report foundation includes vehicle activity preview/export.
- Latest vehicle state already stores odometer and engine-hour inputs when telemetry provides them.
- Organization isolation and vehicle-group authorization are established patterns and must be reused.

## Architecture Decisions

- Keep Phase 5 in the existing modular monolith boundaries:
  - `Fleety.Domain` for maintenance model and invariants.
  - `Fleety.Application` for dashboard/report/maintenance services and DTOs.
  - `Fleety.Infrastructure` for EF repositories and migrations.
  - `Fleety.Web` for APIs and Blazor pages.
- Add dashboard read models as query services, not persisted aggregates, until performance requires materialized summaries.
- Store maintenance plans and records as durable organization-owned entities.
- Compute maintenance due from plan intervals plus vehicle telemetry state: date, odometer, and engine hours.
- Treat "under maintenance" as a vehicle availability/status overlay, not a replacement for latest telemetry status.
- Use organization default timezone for report date boundaries and display defaults.

## Vertical Slices

### Slice 47: Dashboard Summary Foundation

**Goal:** Provide a trusted dashboard data API for fleet status, trips, alerts, distance, idle time, utilization, and driver activity.

**Acceptance criteria:**
- Authenticated `GET /api/dashboard/summary` returns dashboard metrics for the current organization.
- Metrics respect vehicle-group restrictions.
- Metrics link back to existing source routes and filter parameters.
- Application and infrastructure tests cover organization/group scoping and metric correctness.

**Verification:**
- `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj`
- `dotnet test tests\Fleety.Infrastructure.Tests\Fleety.Infrastructure.Tests.csproj`

### Slice 48: Dashboard UI And Drill-Through

**Goal:** Add a protected `/dashboard` page with scan-friendly metric panels and links to source workflows.

**Acceptance criteria:**
- `/dashboard` renders summary cards for fleet status, active trips, open alerts, distance, idle time, utilization, maintenance due, and driver activity.
- Each metric links to the relevant filtered page: `/live`, `/trips`, `/alerts`, `/reports`, or `/maintenance`.
- Main navigation includes Dashboard.
- UI smoke tests cover authenticated render and anonymous rejection.

**Verification:**
- `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --filter RegistryPagesTests`

### Slice 49: Maintenance Domain And Plan APIs

**Goal:** Define maintenance plans based on due date, odometer, and engine-hour intervals.

**Acceptance criteria:**
- Maintenance plans can be created, listed, updated, activated/deactivated, and archived.
- Plans can target an organization, vehicle group, or specific vehicle depending on MVP scope chosen during implementation.
- Plan validation prevents empty trigger definitions.
- APIs and tests enforce organization and vehicle-group access.

**Verification:**
- Domain tests for plan rules.
- API tests for create/list/update/status behavior.

### Slice 50: Maintenance Records And Completion

**Goal:** Record scheduled and completed maintenance work.

**Acceptance criteria:**
- Users can schedule maintenance for a vehicle from a plan or ad hoc.
- Users can complete maintenance with service date, odometer, engine hours, notes, and cost.
- Completing maintenance advances the relevant plan interval baseline.
- Administrative actions are audit logged.

**Verification:**
- Application tests for scheduling/completion and interval advancement.
- Infrastructure tests for persistence and query behavior.

### Slice 51: Maintenance UI

**Goal:** Add a practical `/maintenance` page for plans, due items, and service records.

**Acceptance criteria:**
- Page lists due/overdue/upcoming maintenance.
- Page supports plan create/edit/status and record completion.
- Users can filter by vehicle group, vehicle, due state, and date range.
- Main navigation includes Maintenance.

**Verification:**
- E2E UI smoke tests.
- Manual browser check for plan create and completion flow.

### Slice 52: Vehicle Maintenance Availability

**Goal:** Make vehicles under maintenance visible to dispatch and dashboard users.

**Acceptance criteria:**
- Scheduling active maintenance can mark a vehicle unavailable.
- Completing/canceling maintenance restores availability.
- `/live`, `/vehicles`, and `/dashboard` show maintenance due/unavailable indicators.
- Unavailable state does not hide telemetry or overwrite latest movement status.

**Verification:**
- Application tests for availability transitions.
- UI tests for indicators on affected pages.

### Slice 53: Phase 5 CSV Exports

**Goal:** Add MVP CSV exports for idle time, offline devices, driver activity, maintenance due, and maintenance cost.

**Acceptance criteria:**
- Exports use authenticated application query paths.
- Exports support organization default timezone for date filters.
- Exports enforce vehicle-group authorization.
- `/reports` exposes export actions with practical filters.

**Verification:**
- API tests for CSV headers, rows, filters, and authorization.
- Existing report tests remain green.

### Slice 54: Organization Timezone Report Behavior

**Goal:** Make report date filters and exports consistently use organization timezone defaults.

**Acceptance criteria:**
- Date-only report filters resolve using organization default timezone.
- CSV timestamps and UI labels are consistent and documented.
- Tests cover timezone boundary cases.

**Verification:**
- Application tests for date boundary conversion.
- E2E/API tests for representative report filters.

### Slice 55: Phase 5 Verification And Docs

**Superseded numbering:** Automatic maintenance due generation was inserted before final closure, so final verification is now Slice 56.

### Slice 55: Automatic Maintenance Due Generation

**Goal:** Generate scheduled maintenance records when date, odometer, or engine-hour due markers are reached.

**Acceptance criteria:**
- Active plans create due scheduled records for active vehicles in assigned groups.
- Due generation is idempotent for plan/vehicle pairs that already have scheduled records.
- Vehicle-group restrictions are enforced.

**Verification:**
- Application tests for date, odometer, engine-hour, duplicate, and restricted-group cases.
- E2E/API test for the due generation endpoint.

### Slice 56: Phase 5 Verification And Docs

**Goal:** Close Phase 5 with documentation, context updates, and full verification.

**Acceptance criteria:**
- `docs/user-manual.md`, `context.md`, `docs/architecture-context.md`, and `docs/next-iteration-context.md` reflect Phase 5.
- Full build and test commands pass or any environment blocker is explicitly documented.
- Runtime smoke covers `/dashboard`, `/maintenance`, and report exports.

**Verification:**
- `dotnet build Fleety.slnx --no-restore`
- `dotnet test Fleety.slnx --no-build`
- Local PostgreSQL migration update and page smoke checks.

## Risks

- Dashboard queries may become expensive as source tables grow. Start with direct queries and add persisted aggregates only if tests or profiling show need.
- Maintenance scope can sprawl into full work-order management. Keep Phase 5 to plans, due state, records, costs, and availability.
- Odometer/engine-hour telemetry may be missing for some vehicles. Due state must support unknown counters and date-only plans.
- Timezone behavior can create off-by-one-day report errors. Add explicit boundary tests early.

## Deferred

- Predictive maintenance.
- Inventory/parts management.
- Vendor management.
- Work-order assignment workflow.
- Scheduled report delivery.
- Cost optimization analytics.
