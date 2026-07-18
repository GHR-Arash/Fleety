# Slice 51 Plan: Maintenance UI

## Goal

Add a protected maintenance management page so users can manage plans and service records without calling APIs manually.

## Scope

- Add protected `/maintenance` Blazor page.
- Add primary navigation entry.
- Show plan and record summary counts.
- Filter plans and records by vehicle group and record status.
- Create, edit, activate/deactivate, and archive maintenance plans.
- Schedule maintenance records for active vehicles and active plans.
- Complete and cancel scheduled maintenance records.
- Show plan intervals, next-due markers, assigned groups, record status, readings, cost, and notes.
- Add focused UI smoke tests.
- Update current docs and context.

## Non-Goals

- No maintenance CSV export.
- No automatic due-record generation.
- No vehicle unavailable state mutation.
- No advanced maintenance calendar view.

## Verification

- Focused `RegistryPagesTests` UI coverage.
- Build and full solution tests after implementation.
