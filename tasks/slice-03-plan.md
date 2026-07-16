# Slice 03 Plan: HTTP Telemetry Ingestion

## Overview

Implement the first device telemetry path: authenticated HTTP telemetry submission, validation, idempotency, assignment resolution, and normalized PostgreSQL storage. This slice stops at durable accepted telemetry; latest vehicle state projection, SignalR publishing, and live map updates remain separate follow-up slices.

## Scope

- Device-key authentication for `POST /api/ingestion/http/telemetry`.
- HTTP telemetry request/response contract.
- Telemetry validation and normalization.
- Active tracking device and active device-to-vehicle assignment resolution.
- Normalized telemetry persistence in PostgreSQL.
- Per-device idempotency key enforcement.
- Tests for `202`, `400`, `401`, `403`, `409`, and `422`.
- Manual PostgreSQL verification and compact docs/context updates.

## Architecture Decisions

- Keep user auth and device auth separate. Device telemetry uses the `Authorization: DeviceKey {secret}` header plus body `deviceId` external device ID; it does not use ASP.NET Identity cookies.
- Add a device secret verification method next to the existing secret hashing service so stored PBKDF2 hashes remain opaque to Web/Ingestion code.
- Keep endpoint transport concerns in `Fleety.Web`, normalization and validation in `Fleety.Ingestion`, and persistence ports in `Fleety.Application`/`Fleety.Infrastructure`.
- Persist accepted telemetry as append-only `TelemetryRecord` rows in PostgreSQL first; TimescaleDB remains deferred.
- Enforce idempotency with a database uniqueness constraint on organization, tracking device, and idempotency key.
- Return `409 Conflict` for duplicate idempotency keys without creating a second telemetry record.
- Return `422 Unprocessable Entity` for structurally valid telemetry that cannot be used operationally, including impossible coordinates or missing active vehicle assignment.
- Store both device timestamp and server receipt timestamp on every accepted record.
- Include `RawPayloadRef` as a nullable/reserved field in this slice; raw payload storage and retention jobs are deferred.
- Do not update latest vehicle state or publish SignalR from this slice.

## Task List

### Phase 1: Contract and Validation

- [ ] Task 1: Add HTTP telemetry request and validation result types.
- [ ] Task 2: Add device credential verification contract.

### Checkpoint: Contract

- [ ] Ingestion tests cover payload validation and header requirements.
- [ ] Device secret verification tests pass.

### Phase 2: Telemetry Persistence

- [ ] Task 3: Add telemetry domain model and application repository contract.
- [ ] Task 4: Add EF mapping, repository, unique idempotency index, and migration.

### Checkpoint: Persistence

- [ ] `telemetry_records` exists in the `fleety` schema.
- [ ] Duplicate idempotency keys are impossible per device.
- [ ] Infrastructure tests pass.

### Phase 3: Ingestion Workflow

- [ ] Task 5: Add HTTP telemetry ingestion service.
- [ ] Task 6: Add HTTP telemetry endpoint and response mapping.

### Checkpoint: Endpoint

- [ ] Valid assigned active devices receive `202 Accepted`.
- [ ] Missing/invalid credentials receive `401 Unauthorized`.
- [ ] Inactive devices receive `403 Forbidden`.
- [ ] Duplicate idempotency keys receive `409 Conflict`.
- [ ] Invalid payloads receive `400` or `422` according to failure type.

### Phase 4: Verification and Documentation

- [ ] Task 7: Add E2E coverage for the ingestion contract.
- [ ] Task 8: Manually verify PostgreSQL telemetry ingestion.
- [ ] Task 9: Update docs, project memory, and task tracking.

### Checkpoint: Slice 03 Complete

- [ ] HTTP telemetry ingestion works for assigned active devices.
- [ ] Accepted telemetry is durable and idempotent.
- [ ] Build and tests pass.
- [ ] Next implementation target is latest vehicle state projection.

## Planned API Surface

```http
POST /api/ingestion/http/telemetry
Authorization: DeviceKey {device-secret}
Content-Type: application/json
Idempotency-Key: {stable-message-id}
```

Request body:

```json
{
  "deviceId": "tracker-001",
  "timestamp": "2026-07-12T13:45:00Z",
  "latitude": 35.6892,
  "longitude": 51.3890,
  "speedKph": 42.5,
  "headingDegrees": 87.0,
  "altitudeMeters": 1180.0,
  "accuracyMeters": 8.0,
  "ignitionOn": true,
  "odometerMeters": 12543000,
  "engineHoursSeconds": 361200,
  "batteryPercent": 82,
  "sensors": {
    "doorOpen": false
  }
}
```

Responses:

- `202 Accepted`: telemetry accepted and persisted.
- `400 Bad Request`: required headers or payload shape are missing/invalid.
- `401 Unauthorized`: device credentials are missing or invalid.
- `403 Forbidden`: device is inactive or archived.
- `409 Conflict`: idempotency key was already accepted for this device.
- `422 Unprocessable Entity`: payload is structurally valid but operationally unusable.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Device-key auth leaks into user auth | High | Keep a dedicated device authenticator and do not issue user principals for devices. |
| Duplicate telemetry creates duplicate downstream effects | High | Enforce idempotency in service checks and database uniqueness. |
| Invalid telemetry is silently lost | High | Return deterministic validation responses and persist only accepted telemetry in this slice; invalid telemetry visibility can be expanded later. |
| Assignment lookup races with reassignment | Medium | Resolve only the currently active device assignment at receipt time and store the resolved vehicle ID on the telemetry record. |
| Raw payload retention expands scope | Medium | Reserve `RawPayloadRef` but defer raw payload storage until retention policy work. |
| Timestamp rules are subjective | Medium | Use conservative limits: reject missing/default timestamps, reject far-future timestamps, and defer old replay/import path. |

## Open Questions

- What exact far-future tolerance should telemetry validation use: five minutes, fifteen minutes, or configurable per organization?
- Should old-but-valid telemetry be rejected in this slice, or accepted with a stored validation status and excluded from latest-state processing later?
- Should invalid telemetry attempts be stored now for administrator visibility, or deferred until ingestion observability work?

## Recommendation

- Use a configurable validation options object with conservative defaults and tests.
- Accept only operationally usable telemetry in this slice.
- Defer invalid telemetry storage, rate limiting, and raw payload retention until after the accepted telemetry path is stable.
