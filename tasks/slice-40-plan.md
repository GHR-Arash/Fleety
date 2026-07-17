# Slice 40 Plan: Idle Alert Rules

## Overview

Add idle alert rule evaluation so accepted telemetry can create alerts when a vehicle remains in derived `Idle` state beyond a configured duration.

## Scope

- Add `Idle` as an alert rule type.
- Persist nullable idle duration threshold seconds on alert rules.
- Extend alert rule DTOs, services, APIs, repositories, and UI to handle idle thresholds.
- Add active idle rule lookup by vehicle group.
- Add idle alert creator in `Fleety.Processing.Alerts`.
- Evaluate idle alerts after latest vehicle state projection in HTTP telemetry ingestion.
- Reuse existing alert severity, suppression, list, acknowledge, and resolve behavior.

## Out Of Scope

- Offline alert rule evaluation.
- Notification delivery.
- Alert assignment, notes, escalation, and schedules.
- Continuous idle episode state beyond existing suppression windows.

## Behavior

- Idle rules require `IdleThresholdSeconds`.
- Accepted telemetry creates an idle alert only when the projected latest vehicle state is `Idle` and the telemetry device timestamp is at least the configured idle threshold after the latest non-idle boundary available on the state.
- Duplicate active alerts are suppressed by the existing rule/vehicle/source type/suppression window behavior.

## Verification

- Domain and application tests for idle rule validation/DTO behavior.
- Infrastructure tests for idle rule persistence and active lookup.
- Processing tests for idle alert creation/suppression.
- E2E ingestion test for idle evaluator invocation.
- UI smoke test for idle rule management.
- Full solution test suite.
