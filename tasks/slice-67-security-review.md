# Slice 67 Security Review

## Scope

- User and organization administration.
- CSV exports for trips, reports, maintenance, and geofence events.
- Device telemetry authentication and tracking-device secret exposure.
- Operations metrics and health endpoints.
- SignalR live tracking authorization and vehicle-group boundaries.

## Threat Model Summary

- Assets: tenant fleet data, user accounts, vehicle-group access boundaries, tracking-device secrets, audit records, exported CSV data, operational metrics.
- Trust boundaries: browser-authenticated APIs and Blazor pages, device-key telemetry ingestion, SignalR hub subscriptions, development-only bootstrap/sign-in endpoints, anonymous health checks.
- Primary risks: broken tenant isolation, vehicle-group data disclosure, device credential leakage, admin privilege escalation, export bypasses, unauthenticated operational data disclosure.

## Findings

- No critical release blocker found in this review.
- Authenticated API groups consistently require authorization except for intentional anonymous surfaces:
  - `/health/live`
  - `/health/ready`
  - `/api/ingestion/http/telemetry`, protected by device-key authentication instead of user cookies
  - `/dev/*`, mapped only in Development
- User management APIs call `OrganizationUserService`, which enforces organization administrator access for list/create/update/status/role/group/reset-password workflows.
- Organization settings update enforces organization administrator access in `OrganizationSettingsService`.
- `/api/roles` is authenticated but not admin-only. This exposes static role names only and is accepted for alpha.
- CSV exports reuse application services already responsible for organization and vehicle-group authorization:
  - trip export reuses trip history reads
  - geofence event export reuses geofence event history reads
  - vehicle activity, idle, offline, and driver exports reuse vehicle activity report rows
  - maintenance export reuses maintenance record list reads
- Tracking device list/detail DTOs do not expose plaintext secrets or secret hashes. Plaintext secrets are returned only on create/rotate.
- Device telemetry uses `Authorization: DeviceKey {secret}` and does not require user cookie auth.
- SignalR live tracking subscriptions enforce organization and vehicle-group access through server-side hub checks.

## Tests Added

- Non-admin users cannot change another user's roles through `OrganizationUserService`.
- Non-admin users cannot update organization settings through `OrganizationSettingsService`.

## Accepted Alpha Limitations

- No dedicated security headers/CSP hardening slice has been implemented yet.
- Development `/dev/*` endpoints must remain unavailable outside Development.
- `/api/roles` remains available to any authenticated user.
- Account/session hardening is still deferred: forced session refresh after role/group changes, invitations, and external OIDC if needed.
- Device telemetry rate limiting is handled in Slice 68.

## Recommendation

Proceed to Slice 68 simple ingestion rate limiting, then Slice 69 final Phase 6 closure verification.
