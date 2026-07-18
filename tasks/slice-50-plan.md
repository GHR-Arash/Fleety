# Slice 50 Plan: Maintenance Records and Completion

## Goal

Add operational maintenance records so users can schedule work against vehicles, complete work with readings and cost, and advance preventive maintenance intervals.

## Scope

- Add organization-scoped maintenance record domain model.
- Track scheduled, completed, and cancelled maintenance states.
- Store service date, odometer, engine hours, notes, and cost on completion.
- Add next-due markers to maintenance plans and advance them after completion.
- Persist records and next-due fields through EF Core.
- Add authenticated maintenance record APIs for list, detail, create, complete, and cancel.
- Enforce organization isolation and vehicle-group authorization using the record's vehicle-group context.
- Replace dashboard maintenance due placeholder with a scheduled-record due count.
- Add focused domain, application, infrastructure, and endpoint tests.
- Update current docs and context.

## Non-Goals

- No `/maintenance` Blazor UI in this slice.
- No vehicle unavailable state mutation.
- No predictive maintenance or automatic record generation from telemetry.
- No maintenance CSV export.

## Verification

- Focused domain/application/infrastructure/E2E tests for maintenance records.
- Build and full solution tests after implementation.
