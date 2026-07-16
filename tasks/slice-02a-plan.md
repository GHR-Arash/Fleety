# Slice 02A Plan: Development Sign-In and Bootstrap

## Objective

Add a development-only sign-in/bootstrap path so the protected vehicle-group UI can be verified manually against the local PostgreSQL database. This should create a usable local organization administrator without changing the production authentication strategy or introducing external identity providers.

## Current Entry State

- ASP.NET Core Identity is configured with `FleetyUser` and `FleetyRole`.
- `FleetyDbContext` stores organizations, users, roles, and vehicle groups.
- `ICurrentOrganizationContext` resolves organization, user, role, and vehicle-group claims from authenticated requests.
- `/api/me` and `/api/vehicle-groups` are protected.
- `/vehicle-groups` exists but cannot be manually verified because there is no local sign-in/bootstrap flow.

## Scope

Included:

- Development-only bootstrap for one organization and one administrator user.
- Role seeding for the existing default role constants.
- Claims enrichment so signed-in users receive the organization ID and role claims needed by `HttpCurrentOrganizationContext`.
- Minimal local sign-in/sign-out pages or endpoints.
- Tests proving bootstrap is development-gated and signed-in users can access protected organization-scoped behavior.
- Documentation of the manual local verification flow.

Excluded:

- Production user invite/registration workflow.
- Password reset, email confirmation, lockout UI, MFA, external OIDC, and account management pages.
- General user/role administration.
- Vehicle, driver, device, and assignment features.

## Architecture Decisions

- Keep this explicitly development-only. Production and non-development environments must not expose bootstrap shortcuts.
- Continue using ASP.NET Core Identity cookies as the authentication mechanism.
- Seed real Identity users/roles and organization records so manual testing exercises the same auth and organization context used by protected APIs.
- Add organization and vehicle-group claims through Identity claims or a claims principal factory/transformer, not by weakening `HttpCurrentOrganizationContext`.
- Prefer a small local sign-in page or endpoint over broad Identity UI scaffolding.
- Use configuration for development bootstrap credentials, with safe defaults only in development configuration if needed.

## Dependency Graph

```text
Bootstrap options
  -> organization and role seed service
      -> development bootstrap endpoint/page
          -> local sign-in/sign-out
              -> authenticated manual vehicle-group UI verification
```

## Implementation Slices

### 1. Bootstrap Configuration and Seeding

Define development bootstrap options and a service that can create the default organization, default roles, and default admin user idempotently.

Checkpoint:

- Service can run repeatedly without duplicate organizations, roles, or users.
- Non-development execution is blocked or no-op by design.

### 2. Identity Claims for Organization Context

Ensure signed-in Identity users receive the claims required by `HttpCurrentOrganizationContext`.

Checkpoint:

- Authenticated test user has `fleety:organization_id`, `NameIdentifier`, and role claims.
- `/api/me` returns the expected organization/user/roles for a signed-in user.

### 3. Local Sign-In and Sign-Out

Add minimal UI/endpoints for local development sign-in and sign-out.

Checkpoint:

- Developer can sign in with the bootstrapped account.
- Protected pages redirect/reject anonymous users and work for signed-in users.

### 4. Manual Verification and Documentation

Document the local flow and mark the vehicle-group manual verification checkpoint once verified.

Checkpoint:

- Developer can create and list vehicle groups through `/vehicle-groups`.
- Build and tests pass.

## Verification Strategy

Run after each implementation task:

```powershell
dotnet build Fleety.slnx --configuration Release --no-restore
dotnet test Fleety.slnx --configuration Release --no-build
```

Manual local check:

1. Start PostgreSQL with `docker compose up -d postgres`.
2. Run the web app in Development.
3. Trigger or confirm development bootstrap.
4. Sign in with the local admin account.
5. Open `/api/me` and confirm organization/user/role context.
6. Open `/vehicle-groups`.
7. Create a vehicle group.
8. Refresh and confirm the group remains visible.
9. Sign out and confirm protected pages are no longer accessible.

## Risks and Mitigations

| Risk | Impact | Mitigation |
|------|--------|------------|
| Development bootstrap leaks into production | High | Gate by `IHostEnvironment.IsDevelopment()` and test non-development rejection. |
| Claims do not match `HttpCurrentOrganizationContext` expectations | High | Add E2E coverage for `/api/me` after sign-in. |
| Bootstrap creates duplicate data | Medium | Use stable configured identifiers or unique lookups and idempotent role/user creation. |
| Local auth scope expands into full account management | Medium | Keep account pages to sign-in/sign-out only; defer user management. |
| Manual verification depends on missing database schema/migrations | Medium | Surface schema creation/migration requirement explicitly during implementation. |

## Open Questions

- Should bootstrap be automatic on app startup in Development, or triggered by an explicit `/dev/bootstrap` endpoint?
- Should default development credentials live in `appsettings.Development.json`, user secrets, or only documentation?
- Should the bootstrap user initially have unrestricted vehicle-group access, or should admin role bypass group restrictions until user-management exists?
