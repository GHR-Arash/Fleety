# Slice 42 Plan: Alert Assignment and Notes Foundation

## Goal

Let users take ownership of alerts and record short operational notes from the alert workflow.

## Scope

- Add nullable alert assignment fields for the assigned user and assignment time.
- Add durable alert notes linked to alerts.
- Add authenticated API actions for assign to me, unassign, and add note.
- Show assignment and note context on `/alerts`.
- Keep user directory picker, escalation, schedules, and notifications deferred.

## Verification

- Domain tests for assignment and note validation.
- Application and E2E tests for authorized actions.
- UI smoke coverage for assignment/note controls.
- `dotnet build Fleety.slnx --no-restore`
- `dotnet test Fleety.slnx --no-build`
