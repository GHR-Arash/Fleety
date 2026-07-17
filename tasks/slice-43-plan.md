# Slice 43 Plan: Manual Alert Escalation Foundation

## Goal

Let users manually escalate an active alert so exception workflows can show which alerts need higher attention.

## Scope

- Add alert escalation level and who/when escalation metadata.
- Add authenticated `escalate` alert action.
- Show escalation state and action on `/alerts`.
- Audit escalation actions.
- Keep notifications, automatic schedules, and multi-user routing deferred.

## Verification

- Domain tests for escalation behavior.
- Application and E2E tests for authorized escalation.
- UI smoke coverage for escalation state/action.
- `dotnet build Fleety.slnx --no-restore`
- `dotnet test Fleety.slnx --no-build`
