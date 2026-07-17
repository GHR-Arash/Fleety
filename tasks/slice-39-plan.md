# Slice 39 Plan: Alert Rule Management UI

## Overview

Add a protected Blazor alert rule management page so administrators can manage geofence event and overspeed alert rules without calling the API directly.

## Scope

- Add `/alert-rules` as a protected interactive page.
- List existing non-archived alert rules with status, type, severity, suppression, and assigned vehicle groups.
- Create and edit geofence event rules with geofence event mode.
- Create and edit overspeed rules with speed threshold in kph.
- Activate, deactivate, and archive rules through `AlertRuleService`.
- Add primary navigation, UI smoke coverage, and documentation updates.

## Out Of Scope

- Notification delivery.
- Alert assignment, notes, and escalation.
- Idle/offline rule evaluation.
- Active schedules.
- Alert rule detail pages.

## Verification

- Focused UI smoke tests for `/alert-rules`.
- Full solution test suite.
