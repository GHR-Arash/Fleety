# Slice 49 Plan: Maintenance Domain and Plan APIs

## Goal

Add the maintenance plan foundation so organizations can define preventive maintenance schedules before maintenance records and UI are added.

## Scope

- Add organization-scoped maintenance plan domain model.
- Assign maintenance plans to one or more vehicle groups.
- Support calendar, odometer, and engine-hour due triggers.
- Persist plans and group assignments through EF Core.
- Add authenticated maintenance plan APIs for list, detail, create, update, and status changes.
- Enforce organization isolation and vehicle-group authorization.
- Add focused domain, application, infrastructure, and endpoint tests.
- Update current docs and context.

## Non-Goals

- No maintenance records or completion workflow.
- No vehicle unavailable state.
- No dashboard maintenance metric replacement yet.
- No `/maintenance` UI in this slice.

## Verification

- Focused domain/application/E2E tests for maintenance plan behavior.
- Build and full solution tests after implementation.
