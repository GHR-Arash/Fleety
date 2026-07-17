# Slice 41 Plan: Offline Alert Rules

## Goal

Implement configurable offline alert rules so vehicles can raise rule-linked alerts when their latest telemetry becomes stale.

## Scope

- Add `Offline` alert rule type and `TelemetryOffline` alert source type.
- Persist nullable `OfflineThresholdSeconds` on alert rules.
- Extend alert rule API DTOs, repository queries, and `/alert-rules` UI for offline rules.
- Create offline alerts from latest vehicle state offline evaluation with existing source idempotency and suppression semantics.
- Update alert filtering, docs, context, and focused tests.

## Verification

- Domain/application/processing/infrastructure tests for offline rule creation and lookup.
- E2E alert rule endpoint/UI coverage for offline rule configuration.
- `dotnet build Fleety.slnx --no-restore`
- `dotnet test Fleety.slnx --no-build`
