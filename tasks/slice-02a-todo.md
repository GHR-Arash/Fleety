# Slice 02A Todo: Development Sign-In and Bootstrap

## Task 1: Add Development Bootstrap Options

**Description:** Define configuration for the local development organization and administrator account without changing production auth behavior.

**Acceptance criteria:**

- [x] Bootstrap options include organization name, timezone, admin email, admin display name, and admin password source.
- [x] Options are only used in Development.
- [x] Missing or unsafe configuration produces a clear development-time error.

**Verification:**

- [x] Unit tests cover option validation.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`

**Dependencies:** None.

**Files likely touched:**

- `src/Fleety.Web/**`
- `src/Fleety.Infrastructure/**`
- `tests/**`

**Estimated scope:** Small.

## Task 2: Add Idempotent Development Seed Service

**Description:** Create the default organization, Identity roles, and administrator user for local development.

**Acceptance criteria:**

- [x] Seed service creates one organization if missing.
- [x] Seed service creates all `FleetyRoles.All` roles if missing.
- [x] Seed service creates or updates the development admin user with organization ID and active status.
- [x] Running the seed service multiple times does not create duplicates.

**Verification:**

- [ ] Tests cover idempotent organization, role, and user creation.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 1.

**Files likely touched:**

- `src/Fleety.Web/**`
- `src/Fleety.Infrastructure/**`
- `tests/Fleety.Infrastructure.Tests/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 3: Add Identity Claims for Fleety Context

**Description:** Ensure signed-in Identity users receive the organization, user, role, and vehicle-group claims expected by `HttpCurrentOrganizationContext`.

**Acceptance criteria:**

- [x] Authenticated users receive `fleety:organization_id`.
- [x] Authenticated users receive `ClaimTypes.NameIdentifier`.
- [x] Authenticated users receive role claims.
- [x] Vehicle-group claims are empty until user/group access management exists.

**Verification:**

- [ ] Tests prove `/api/me` returns expected organization/user/role values for a signed-in seeded user.
- [ ] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Web/**`
- `src/Fleety.Infrastructure/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 4: Add Development Bootstrap Endpoint

**Description:** Add an explicit Development-only endpoint to run bootstrap setup for local manual verification.

**Acceptance criteria:**

- [x] `POST /dev/bootstrap` runs only in Development.
- [x] Non-development environments return not found or forbidden.
- [x] Endpoint returns enough non-secret information to confirm the seeded organization and admin user.
- [x] Endpoint never returns the admin password.

**Verification:**

- [x] E2E tests prove Development access and non-development rejection.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 2.

**Files likely touched:**

- `src/Fleety.Web/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Small.

## Task 5: Add Minimal Local Sign-In and Sign-Out

**Description:** Add minimal development-friendly sign-in and sign-out pages or endpoints backed by ASP.NET Core Identity cookies.

**Acceptance criteria:**

- [x] Local sign-in accepts the seeded admin credentials.
- [x] Successful sign-in creates the Identity application cookie.
- [x] Sign-out clears the cookie.
- [x] Failed sign-in returns a clear error without revealing whether the user exists.

**Verification:**

- [ ] E2E test proves sign-in can access `/api/me`.
- [ ] E2E test proves sign-out removes protected access.
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 3, Task 4.

**Files likely touched:**

- `src/Fleety.Web/**`
- `tests/Fleety.E2E.Tests/**`

**Estimated scope:** Medium.

## Task 6: Verify Vehicle Group UI Manually

**Description:** Use the development bootstrap and sign-in flow to verify the existing vehicle-group UI against the local database.

**Acceptance criteria:**

- [x] Developer can bootstrap local auth.
- [x] Developer can sign in as the local organization administrator.
- [x] `/vehicle-groups` loads as authenticated.
- [x] Developer can create and refresh-list a vehicle group.

**Verification:**

- [x] Manual local check is completed.
- [x] `dotnet build Fleety.slnx --configuration Release --no-restore`
- [x] `dotnet test Fleety.slnx --configuration Release --no-build`

**Dependencies:** Task 5.

**Files likely touched:**

- `tasks/slice-02-todo.md`
- `tasks/phase-01-todo.md`
- `docs/architecture-context.md`
- `docs/next-iteration-context.md`
- `context.md`

**Estimated scope:** Small.

## Checkpoint: Development Bootstrap Complete

- [x] Protected UI can be exercised locally.
- [x] `/api/me` works for the seeded admin.
- [x] Vehicle group manual verification is complete.
- [x] Development-only behavior is tested against accidental non-development exposure.
- [x] Build and tests pass.
