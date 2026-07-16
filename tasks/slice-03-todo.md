# Slice 03 Todo: HTTP Telemetry Ingestion

## Task 1: Add HTTP Telemetry Contract and Validation Types

**Description:** Define the HTTP telemetry request DTO and validation categories used by the ingestion workflow.

**Acceptance criteria:**

- [x] Request type includes external device ID, device timestamp, coordinates, speed, heading, altitude, accuracy, ignition, odometer, engine hours, battery percent, and sensors.
- [x] Validation distinguishes bad request failures from unprocessable telemetry failures.
- [x] Missing required fields, malformed timestamps, negative speed, negative accuracy, negative odometer, and negative engine hours are rejected.
- [x] Latitude, longitude, heading, and far-future timestamp rules are explicit and test-covered.

**Verification:**

- [x] Ingestion tests cover valid payload validation.
- [x] Ingestion tests cover representative `400` and `422` validation failures.
- [x] `dotnet test tests\Fleety.Ingestion.Tests\Fleety.Ingestion.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice03\`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Ingestion/**`
- `tests/Fleety.Ingestion.Tests/**`

**Estimated scope:** Medium.

## Task 2: Add Device Credential Verification

**Description:** Extend the tracking device secret boundary so ingestion can verify `DeviceKey` secrets against stored PBKDF2 hashes without exposing hashes to Web code.

**Acceptance criteria:**

- [x] Secret service exposes `VerifySecret(plaintextSecret, secretHash)`.
- [x] Verification uses the existing PBKDF2-SHA256 hash format.
- [x] Invalid or malformed stored hashes fail closed.
- [x] Tests cover valid, invalid, and malformed verification.

**Verification:**

- [x] Infrastructure tests cover secret verification behavior.
- [x] Existing tracking device create/rotate tests still pass.

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Application/Fleet/ITrackingDeviceSecretService.cs`
- `src/Fleety.Infrastructure/Fleet/TrackingDeviceSecretService.cs`
- `tests/Fleety.Infrastructure.Tests/**`

**Estimated scope:** Small.

## Task 3: Add Telemetry Domain Model and Repository Contract

**Description:** Add the append-only normalized telemetry record model and application repository port.

**Acceptance criteria:**

- [x] `TelemetryRecord` includes organization, vehicle, tracking device, idempotency key, device timestamp, received timestamp, coordinates, optional telemetry fields, raw payload reference, and validation status.
- [x] Constructor rejects empty idempotency keys, invalid timestamps, and impossible numeric values.
- [x] Repository contract supports add, duplicate-idempotency check, and list/query helpers needed by tests.
- [x] Accepted records distinguish `DeviceTimestamp` from `ReceivedAt`.

**Verification:**

- [x] Domain tests cover creation and invalid values.
- [x] Application compile verifies repository contract usage.

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `tests/Fleety.Domain.Tests/**`

**Estimated scope:** Medium.

## Task 4: Add Telemetry Persistence and Migration

**Description:** Persist normalized telemetry records in PostgreSQL with per-device idempotency enforcement.

**Acceptance criteria:**

- [x] `FleetyDbContext` maps `telemetry_records` under the `fleety` schema.
- [x] Unique index enforces organization, tracking device, and idempotency key.
- [x] Indexes support organization/vehicle/device timestamp queries.
- [x] EF repository implements telemetry repository contract.
- [x] `AddTelemetryRecords` migration exists.

**Verification:**

- [x] Infrastructure tests cover EF mapping and DI registration.
- [x] `.\scripts\ef.ps1 migrations add AddTelemetryRecords --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj --output-dir Persistence\Migrations`
- [x] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-slice03\`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/**`
- `src/Fleety.Infrastructure/**`
- `tests/Fleety.Infrastructure.Tests/**`

**Estimated scope:** Medium.

## Task 5: Add HTTP Telemetry Ingestion Service

**Description:** Implement the core ingestion use case: authenticate device, validate payload, resolve active assignment, enforce idempotency, and persist accepted telemetry.

**Acceptance criteria:**

- [x] Missing or malformed `Authorization: DeviceKey ...` returns an unauthorized result.
- [x] Unknown external device ID or invalid secret returns an unauthorized result.
- [x] Inactive or archived devices return a forbidden result.
- [x] Devices without active vehicle assignment return an unprocessable result.
- [x] Duplicate idempotency keys return a conflict result without adding a telemetry record.
- [x] Accepted telemetry records include device timestamp and server receipt timestamp.

**Verification:**

- [x] E2E tests cover success, unauthorized, forbidden, conflict, and unprocessable paths.
- [x] E2E tests confirm duplicate telemetry does not create a second record.

**Dependencies:** Tasks 2, 3, and 4.

**Files likely touched:**

- `src/Fleety.Ingestion/**`
- `src/Fleety.Application/**`
- `tests/Fleety.Ingestion.Tests/**`

**Estimated scope:** Medium.

## Task 6: Add HTTP Telemetry Endpoint

**Description:** Expose `POST /api/ingestion/http/telemetry` and map ingestion service results to the required HTTP statuses.

**Acceptance criteria:**

- [x] Endpoint route matches `TelemetryIngestionDefaults.HttpTelemetryRoute`.
- [x] Endpoint reads `Authorization` and `Idempotency-Key` headers.
- [x] Endpoint returns `202`, `400`, `401`, `403`, `409`, and `422` as appropriate.
- [x] Endpoint does not require ASP.NET Identity cookie authentication.
- [x] Endpoint is registered in `Program.cs`.

**Verification:**

- [x] E2E tests cover each required status code.
- [x] E2E test confirms valid telemetry persists a record.

**Dependencies:** Task 5.

**Files likely touched:**

- `src/Fleety.Web/Api/**`
- `src/Fleety.Web/Program.cs`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 7: Add Contract and Idempotency E2E Coverage

**Description:** Add focused integration coverage for the end-to-end HTTP telemetry contract through Web, Ingestion, Application, and Infrastructure test seams.

**Acceptance criteria:**

- [x] Valid assigned active device request returns `202`.
- [x] Missing credentials return `401`.
- [x] Invalid credentials return `401`.
- [x] Inactive device returns `403`.
- [x] Duplicate idempotency key returns `409`.
- [x] Impossible coordinates or missing active assignment return `422`.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice03\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-slice03\`

**Dependencies:** Task 6.

**Files likely touched:**

- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 8: Manual PostgreSQL Verification

**Description:** Verify accepted telemetry against the real local PostgreSQL database.

**Acceptance criteria:**

- [x] Local dev database has the telemetry migration applied.
- [x] A valid request from an active assigned device creates one telemetry row.
- [x] A duplicate request with the same idempotency key does not create a second telemetry row.
- [x] Stored row includes organization, vehicle, device, idempotency key, device timestamp, received timestamp, latitude, and longitude.

**Verification:**

- [x] `docker compose up -d postgres`
- [x] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] Manual HTTP telemetry post completed.
- [x] PostgreSQL query confirms telemetry row.

**Dependencies:** Task 7.

**Files likely touched:**

- None expected beyond verification notes.

**Estimated scope:** Small.

## Task 9: Update Documentation and Task Tracking

**Description:** Update project memory and user-facing docs for HTTP telemetry ingestion.

**Acceptance criteria:**

- [x] `docs/user-manual.md` documents the HTTP telemetry endpoint, headers, payload shape, and expected statuses.
- [x] `context.md`, architecture context, and next-iteration context reflect accepted telemetry persistence and known limitations.
- [x] `tasks/phase-01-todo.md` marks HTTP telemetry ingestion complete.
- [x] Next target is latest vehicle state projection.

**Verification:**

- [x] Documentation is compact and current.
- [x] No stale "telemetry ingestion not implemented" user-facing text remains.

**Dependencies:** Task 8.

**Files likely touched:**

- `docs/user-manual.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-03-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 03 Complete

- [x] HTTP telemetry endpoint exists.
- [x] Device-key authentication works.
- [x] Active assignment is required.
- [x] Accepted telemetry is persisted once per device/idempotency key.
- [x] PostgreSQL manual verification is complete.
- [x] Build and tests pass.
- [x] Project docs are current.
