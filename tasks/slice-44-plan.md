# Slice 44 Plan: Selected Alert Assignment

## Goal

Let dispatch/admin users assign an alert to another active user in their organization, not only to themselves.

## Scope

- Add an organization-scoped active user assignee lookup.
- Add selected-user alert assignment in `AlertActionService`.
- Expose `POST /api/alerts/{alertId}/assign`.
- Add an assignee picker to `/alerts`.
- Keep assign-to-me, unassign, notes, escalation, acknowledge, and resolve behavior unchanged.

## Verification

- Application tests for selected assignee assignment and unknown assignee rejection.
- API test for selected-user assignment.
- UI render test for assignee picker.
- Infrastructure test for active same-organization assignee lookup.
- Full solution build/test before commit.
