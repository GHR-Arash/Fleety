# Slice 02F Todo: Administrative Audit Logging

## Task 1: Add Audit Domain Model

**Description:** Add the append-only audit record model used to capture administrative asset changes.

**Acceptance criteria:**

- [x] `AuditRecord` includes ID, organization ID, optional actor user ID, action, target type, target ID, occurred timestamp, and metadata.
- [x] Invalid organization IDs, empty action/target fields, empty target IDs, and invalid timestamps are rejected.
- [x] Audit action constants exist for asset and assignment workflows.
- [x] Audit records do not expose mutating methods that overwrite prior records.

**Verification:**

- [x] Domain tests cover creation, invalid values, and metadata storage.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-audit\`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Domain/**`
- `src/Fleety.Application/**`
- `tests/Fleety.Domain.Tests/**`
- `tests/Fleety.Application.Tests/**`

**Estimated scope:** Medium.

## Task 2: Add Audit Persistence and Migration

**Description:** Persist audit records in PostgreSQL and register the audit repository in infrastructure composition.

**Acceptance criteria:**

- [x] `FleetyDbContext` maps `audit_records` under the `fleety` schema.
- [x] Audit metadata is stored as structured JSON.
- [x] Indexes support organization/time and organization/target lookup.
- [x] Audit repository can add records and list records for test/debug verification.
- [x] `AddAuditRecords` migration exists.

**Verification:**

- [x] Infrastructure tests cover EF mapping and DI registration.
- [x] `.\scripts\ef.ps1 migrations add AddAuditRecords --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj --output-dir Persistence\Migrations`
- [x] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore -p:BaseOutputPath=.artifacts\release-bin-audit\`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Infrastructure/Persistence/FleetyDbContext.cs`
- `src/Fleety.Infrastructure/Persistence/Migrations/**`
- `src/Fleety.Infrastructure/Composition/ServiceCollectionExtensions.cs`
- `tests/Fleety.Infrastructure.Tests/**`

**Estimated scope:** Medium.

## Task 3: Add Audit Writer Application Contract

**Description:** Add a small application-level audit writer used by fleet services to append safe audit records.

**Acceptance criteria:**

- [x] `IAuditWriter` accepts action, target, and safe metadata while resolving organization and actor from current context.
- [x] Audit writer records use current UTC time consistently.
- [x] Audit writer can be mocked or faked in application service tests.
- [x] Metadata construction avoids ad hoc JSON strings in services.

**Verification:**

- [x] Application tests cover audit writer behavior or service interaction with a fake writer.
- [x] `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-audit\`

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Application/**`
- `src/Fleety.Infrastructure/**`
- `tests/Fleety.Application.Tests/**`

**Estimated scope:** Medium.

## Task 4: Audit Vehicle Group, Vehicle, and Driver Workflows

**Description:** Write audit records from existing vehicle group, vehicle, and driver application service operations.

**Acceptance criteria:**

- [x] Vehicle group create and update write audit records.
- [x] Vehicle create, update, and archive write audit records.
- [x] Driver create, update, status change, and archive write audit records.
- [x] Audit metadata includes only safe identifiers and changed operational fields.

**Verification:**

- [x] Application/E2E tests confirm representative audit records for vehicle and driver changes.
- [x] `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-audit\`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Application/Fleet/**`
- `tests/Fleety.Application.Tests/Fleet/**`

**Estimated scope:** Medium.

## Task 5: Audit Tracking Device Workflows

**Description:** Write audit records for tracking device create, status change, and secret rotation without storing credentials.

**Acceptance criteria:**

- [x] Tracking device create writes an audit record.
- [x] Tracking device status changes write audit records.
- [x] Secret rotation writes an audit record.
- [x] Audit metadata never includes plaintext secrets or secret hashes.

**Verification:**

- [x] Application tests confirm device audit records are written.
- [x] Tests assert rotate-secret audit metadata excludes plaintext secrets and hashes.
- [x] `dotnet test tests\Fleety.Application.Tests\Fleety.Application.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-audit\`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Application/Fleet/**`
- `tests/Fleety.Application.Tests/Fleet/**`

**Estimated scope:** Medium.

## Task 6: Audit Assignment Workflows

**Description:** Write audit records when driver and device assignments are created or ended.

**Acceptance criteria:**

- [x] Driver assignment create and end write audit records.
- [x] Device assignment create and end write audit records.
- [x] Audit metadata includes vehicle/driver/device IDs and assignment start/end timestamps.
- [x] Failed conflict/validation attempts do not write success audit records.

**Verification:**

- [x] E2E tests confirm assignment audit records are written.
- [x] Existing conflict tests cover rejected assignment attempts.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-audit\`

**Dependencies:** Task 3.

**Files likely touched:**

- `src/Fleety.Application/Fleet/**`
- `tests/Fleety.Application.Tests/Fleet/**`

**Estimated scope:** Medium.

## Task 7: Add E2E Audit Coverage

**Description:** Prove representative authenticated API workflows persist audit records through the real web and infrastructure stack.

**Acceptance criteria:**

- [x] E2E tests confirm vehicle create/archive writes audit records.
- [x] Application tests confirm driver status change writes an audit record.
- [x] Application tests confirm tracking device secret rotation writes an audit record without storing secrets.
- [x] E2E tests confirm assignment create/end writes audit records.

**Verification:**

- [x] `dotnet test tests\Fleety.E2E.Tests\Fleety.E2E.Tests.csproj --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-audit\`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build -p:BaseOutputPath=.artifacts\release-bin-audit\`

**Dependencies:** Tasks 4, 5, and 6.

**Files likely touched:**

- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 8: Manual PostgreSQL Verification

**Description:** Verify audit rows are written against the real local PostgreSQL database.

**Acceptance criteria:**

- [x] Vehicle group action creates rows in `fleety.audit_records`.
- [x] Audit rows include the current organization and actor user.
- [x] Device secret rotation audit tests confirm rows do not contain plaintext secrets or hashes.
- [x] Audit rows are ordered by occurrence time for the organization.

**Verification:**

- [x] `docker compose up -d postgres`
- [x] `.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj`
- [x] Built DLL launched with Development environment for API verification.
- [x] Manual PostgreSQL audit check completed.

**Dependencies:** Task 7.

**Files likely touched:**

- None expected beyond verification notes.

**Estimated scope:** Small.

## Task 9: Update Documentation and Task Tracking

**Description:** Update project memory and planning artifacts to reflect completed audit logging.

**Acceptance criteria:**

- [x] `context.md`, architecture context, and next-iteration context mention audit logging implementation and limitations.
- [x] `tasks/slice-02-todo.md` and `tasks/phase-01-todo.md` mark administrative audit logging complete.
- [x] `docs/user-manual.md` notes that administrative changes are audit logged, without documenting an audit browsing UI.
- [x] Next target is HTTP telemetry ingestion.

**Verification:**

- [x] Documentation is compact and current.
- [x] No stale "audit logging not implemented" text remains.

**Dependencies:** Task 8.

**Files likely touched:**

- `context.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `docs/user-manual.md`
- `tasks/slice-02-todo.md`
- `tasks/phase-01-todo.md`
- `tasks/slice-02f-todo.md`

**Estimated scope:** Small.

## Checkpoint: Slice 02F Complete

- [x] Audit records are persisted for administrative asset and assignment changes.
- [x] Audit metadata excludes device secrets and hashes.
- [x] Organization and actor context are recorded.
- [x] PostgreSQL manual verification is complete.
- [x] Build and tests pass.
- [x] Project docs are current.
