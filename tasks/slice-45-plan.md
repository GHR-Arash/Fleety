# Slice 45 Plan: In-App Alert Notifications

## Goal

Create durable in-app notification records when new alerts are created.

## Scope

- Add alert notification domain, repository, read service, and mark-read action.
- Persist notification records with organization, optional recipient user, alert ID, title/body, status, and timestamps.
- Create a notification record only when an alert is actually created after rule matching and suppression.
- Add authenticated notification list and mark-read APIs.
- Show a compact notification list on `/alerts`.

## Out of Scope

- Email, SMS, webhook, push delivery.
- Notification preferences.
- Automatic escalation policies and schedules.

## Verification

- Domain/application tests for notification lifecycle.
- Processing tests for notification creation when alerts are created.
- API/UI tests for listing and marking notifications read.
- Full solution build/test.
