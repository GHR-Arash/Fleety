# Slice 48 Plan: Dashboard UI and Drill-Through

## Goal

Add a protected dashboard page that makes the existing dashboard summary API usable from the product UI.

## Scope

- Add `/dashboard` as a protected Blazor interactive server page.
- Load vehicle groups for filtering.
- Load `DashboardSummaryService` for organization-scoped and vehicle-group-authorized metrics.
- Render dashboard metric cards, fleet status counts, trip summary, alert summary, and maintenance placeholder state.
- Preserve source drill-through links from `DashboardSummaryDto`.
- Add primary navigation and smoke coverage.
- Update current docs and working context.

## Non-Goals

- No new dashboard metrics beyond the existing summary service.
- No maintenance persistence or maintenance UI.
- No charts or browser-only visualization library.

## Verification

- Focused E2E UI smoke test for `/dashboard`.
- Build and full solution tests after implementation.
