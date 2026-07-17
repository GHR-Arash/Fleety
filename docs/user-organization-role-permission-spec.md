# Spec: User, Organization, Role, and Permission Administration

## Assumptions

1. Fleety keeps ASP.NET Core Identity as the user and role system.
2. This feature is a web/admin feature in `Fleety.Web`, not a separate identity service.
3. Organization isolation remains mandatory: admins can manage only users in their own organization.
4. Vehicle-group access remains claim-based using `fleety:vehicle_group_id`.
5. A user with no vehicle-group claims has full organization vehicle-group access.
6. First release supports admin-created users with temporary passwords; email invitation delivery is deferred unless explicitly pulled forward.
7. Role names stay fixed to the existing `FleetyRoles` constants for now.

## Objective

Build a production-facing administration area where organization administrators can manage organization users, roles, status, and vehicle-group access without using development bootstrap endpoints or direct database changes.

Primary users:

- Organization administrators who manage user access.
- Fleet managers who need to understand who has access.
- Support/development users verifying authorization behavior.

This closes the remaining Phase 1 gap around "manage organizations, users, roles, and vehicle-group access."

## Tech Stack

- .NET 10
- ASP.NET Core Identity
- EF Core / PostgreSQL through `FleetyDbContext`
- Blazor Interactive Server in `Fleety.Web`
- xUnit test projects under `tests/`

Existing identity model:

- `FleetyUser`
  - `Id`
  - `OrganizationId`
  - `DisplayName`
  - `Email`
  - `UserName`
  - `IsActive`
- `FleetyRole`
- `FleetyRoles`
  - `Organization Administrator`
  - `Fleet Manager`
  - `Dispatcher`
  - `Maintenance Manager`
  - `Driver`
  - `Read-Only Viewer`
- `FleetyClaimTypes`
  - `fleety:organization_id`
  - `fleety:vehicle_group_id`

## Commands

Restore:

```powershell
dotnet restore Fleety.slnx
```

Build:

```powershell
dotnet build Fleety.slnx --no-restore
```

Test:

```powershell
dotnet test Fleety.slnx --no-build
```

Run web app:

```powershell
dotnet run --project src/Fleety.Web/Fleety.Web.csproj --urls http://127.0.0.1:5128
```

Apply migrations:

```powershell
.\scripts\ef.ps1 database update --project src\Fleety.Infrastructure\Fleety.Infrastructure.csproj --startup-project src\Fleety.Web\Fleety.Web.csproj
```

## Project Structure

- `src/Fleety.Domain`
  - No new domain aggregate required for the first slice unless role/permission policy becomes richer than Identity roles and claims.
- `src/Fleety.Application/Identity`
  - User admin DTOs, request models, service, and repository ports.
- `src/Fleety.Infrastructure/Identity`
  - Identity-backed repository implementation using `UserManager<FleetyUser>`, `RoleManager<FleetyRole>`, and `FleetyDbContext`.
- `src/Fleety.Web/Api`
  - Authenticated user-admin endpoints.
- `src/Fleety.Web/Components/Pages`
  - `/users` administration page.
- `tests/Fleety.Application.Tests`
  - User admin service behavior and authorization tests.
- `tests/Fleety.Infrastructure.Tests`
  - Identity persistence/query tests where practical.
- `tests/Fleety.E2E.Tests`
  - API and protected UI smoke tests.
- `docs/user-manual.md`
  - Updated when the workflow becomes usable.

## Product Scope

### Slice 1: User Admin Read Model

Add a protected `/users` page and APIs that list current-organization users.

The list must show:

- Display name
- Email
- Active/inactive status
- Roles
- Vehicle-group access summary
- Created/updated timestamps if available from Identity model or omitted if not currently stored

Acceptance:

- Organization administrators can open `/users`.
- Users from other organizations never appear.
- Non-admin roles cannot access user administration.
- Vehicle-group access is visible as "All groups" or named groups.

### Slice 2: Create and Edit Users

Allow organization administrators to create and edit organization users.

Create fields:

- Display name
- Email
- Initial role set
- Vehicle-group access
- Temporary password
- Active status defaults to active

Edit fields:

- Display name
- Roles
- Vehicle-group access
- Active status

Acceptance:

- New users are created only in the current organization.
- Email/user name is unique enough for ASP.NET Identity constraints.
- At least one role is required.
- Role names must be from `FleetyRoles.All`.
- Vehicle-group IDs must belong to the current organization.
- Admin cannot create or assign roles outside the fixed allowed role list.

### Slice 3: Activate/Deactivate Users

Allow admins to deactivate and reactivate users.

Acceptance:

- Deactivated users cannot sign in.
- Deactivated users remain visible in `/users`.
- Deactivation does not delete audit/history records.
- Admin cannot deactivate their own user if they are the only active organization administrator.

### Slice 4: Role and Vehicle-Group Permission Editing

Allow admins to change roles and vehicle-group claims for existing users.

Permission rules:

- `Organization Administrator`: full organization access; vehicle-group restrictions are ignored or cleared.
- `Fleet Manager`: can be full organization or vehicle-group restricted.
- `Dispatcher`: can be full organization or vehicle-group restricted.
- `Maintenance Manager`: can be full organization or vehicle-group restricted.
- `Driver`: should normally be restricted; exact driver-to-user mapping is deferred.
- `Read-Only Viewer`: can be full organization or vehicle-group restricted.

Acceptance:

- Vehicle-group claim changes take effect on next sign-in or after a security-stamp refresh mechanism is added.
- Current `/api/me` reflects role and vehicle-group claims after sign-in.
- Existing server-side vehicle-group authorization behavior remains unchanged.

### Slice 5: Organization Settings Read/Edit

Add `/organization` or a tab in `/users` for organization-level settings.

First fields:

- Organization name
- Default timezone

Acceptance:

- Only organization administrators can edit.
- Changes are organization-scoped.
- No billing, plan, retention, or external identity settings in this slice.

### Slice 6: Admin Password Reset

Allow organization administrators to reset a user password inside their own organization.

Reset behavior:

- Admin chooses a new temporary password or asks the system to generate one.
- The temporary password is returned once in the response/UI.
- Plaintext password is never stored and is never shown again.
- Target user keeps the same organization, roles, vehicle-group access, and active/inactive status.

Acceptance:

- Admin can reset another current-organization user's password.
- Admin cannot reset a user outside their organization.
- Non-admin users cannot reset other users' passwords.
- Reset action is audited without storing the plaintext password.
- Resetting an inactive user's password does not reactivate that user.

### Slice 7: Self-Service Change Password

Allow signed-in users to change their own password.

Change behavior:

- User enters current password.
- User enters and confirms new password.
- New password must satisfy ASP.NET Core Identity password policy.
- Existing sessions remain active unless session invalidation is explicitly added later.

Acceptance:

- Signed-in user can change their own password from an `/account` page.
- Current password is required.
- Wrong current password returns a validation error.
- User cannot change another user's password through this flow.
- Change action is audited without storing plaintext password.

## API Shape

Proposed endpoints:

```text
GET    /api/users
POST   /api/users
GET    /api/users/{userId}
PATCH  /api/users/{userId}
PATCH  /api/users/{userId}/status
PATCH  /api/users/{userId}/roles
PATCH  /api/users/{userId}/vehicle-groups
POST   /api/users/{userId}/reset-password
POST   /api/account/change-password
GET    /api/roles
GET    /api/organization
PATCH  /api/organization
```

All endpoints require authorization. User administration write endpoints require `Organization Administrator`.

Example create request:

```json
{
  "displayName": "Jane Dispatcher",
  "email": "jane.dispatcher@example.com",
  "temporaryPassword": "ChangeMe123!",
  "roles": ["Dispatcher"],
  "vehicleGroupIds": ["00000000-0000-0000-0000-000000000000"]
}
```

Example user response:

```json
{
  "id": "00000000-0000-0000-0000-000000000000",
  "organizationId": "00000000-0000-0000-0000-000000000000",
  "displayName": "Jane Dispatcher",
  "email": "jane.dispatcher@example.com",
  "isActive": true,
  "roles": ["Dispatcher"],
  "vehicleGroupIds": ["00000000-0000-0000-0000-000000000000"],
  "vehicleGroupAccessSummary": "North Region"
}
```

Example admin reset-password request:

```json
{
  "temporaryPassword": "ChangeMe123!"
}
```

Example self change-password request:

```json
{
  "currentPassword": "OldPassword123!",
  "newPassword": "NewPassword123!",
  "confirmNewPassword": "NewPassword123!"
}
```

## UI Requirements

Use `/users` as the primary page.

Layout:

- Top-level page title: `Users`
- Dense admin table, not a marketing layout.
- Filters for status, role, and vehicle group.
- Primary actions:
  - Create user
  - Edit user
  - Activate/deactivate
  - Manage roles
  - Manage vehicle-group access
  - Reset password

Controls:

- Role assignment: checkbox list or multi-select.
- Vehicle-group assignment: checkbox list with "All groups" option.
- Status: toggle or explicit activate/deactivate button.
- Create/edit forms: inline panel or modal.
- Reset password: admin-only action with confirmation and one-time password display.

Add `/account` for signed-in user account actions:

- Show current display name and email.
- Change password form with current password, new password, and confirm new password.
- Show validation errors from Identity password policy.

Required empty/error states:

- No users.
- No vehicle groups.
- Validation failure.
- Unauthorized access.

## Code Style

Follow existing application-service style: request DTOs, `ApplicationResult<T>`, organization context, repository port, infrastructure adapter.

Example:

```csharp
public sealed record CreateOrganizationUserRequest(
    string DisplayName,
    string Email,
    string TemporaryPassword,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed class OrganizationUserService(
    ICurrentOrganizationContext currentOrganization,
    IOrganizationUserRepository users,
    IVehicleGroupRepository vehicleGroups)
{
    /// <summary>Creates an active user scoped to the current organization.</summary>
    public async Task<ApplicationResult<OrganizationUserDto>> CreateAsync(
        CreateOrganizationUserRequest request,
        CancellationToken cancellationToken = default)
    {
        // Validate role names, vehicle-group ownership, then create through Identity.
    }
}
```

Naming:

- Use `OrganizationUser` for admin-facing user-management types.
- Keep Identity implementation types in Infrastructure.
- Do not expose `FleetyUser` directly from APIs.
- Prefer `Guid` in DTOs and value objects inside services/repositories.

## Testing Strategy

Application tests:

- List users returns only current organization.
- Create rejects invalid roles.
- Create rejects vehicle groups outside organization.
- Update roles preserves at least one active organization administrator.
- Deactivate rejects self-deactivation when last active admin.
- Admin password reset rejects users outside organization.
- Self password change requires current password.

Infrastructure tests:

- Repository projects Identity users, roles, and vehicle-group claims.
- Role assignment persists through Identity role tables.
- Vehicle-group claims persist and are readable.

E2E/API tests:

- Anonymous requests are rejected.
- Non-admin authenticated user gets `403`.
- Organization admin can list/create/update/deactivate users.
- Organization admin can reset current-organization user password.
- Signed-in user can change their own password.
- Other-organization users are not visible or mutable.

UI tests:

- `/users` rejects anonymous users.
- `/users` renders for organization admin.
- Table shows role/status/group access.
- Create/edit controls render.
- Reset password action renders for admins.
- `/account` renders change-password form for signed-in users.

Full verification:

```powershell
dotnet build Fleety.slnx --no-restore
dotnet test Fleety.slnx --no-build
```

## Security and Authorization

Always:

- Enforce organization isolation in application services and infrastructure queries.
- Require `Organization Administrator` for user and organization management writes.
- Validate role names against `FleetyRoles.All`.
- Validate vehicle-group IDs belong to the current organization.
- Keep server-side vehicle-group authorization as the source of truth.
- Audit user, role, status, and vehicle-group access changes.
- Audit password reset and password change actions without storing plaintext passwords.
- Avoid returning password hashes, security stamps, lockout internals, or Identity implementation details.

Ask first:

- Adding email invitation delivery.
- Adding external OIDC/SAML.
- Changing role names or adding custom permissions.
- Adding a new permission table.
- Changing cookie/session security-stamp behavior.
- Adding bulk user import.
- Forcing all sessions to sign out after password change/reset.

Never:

- Let an admin modify users outside their organization.
- Let a user remove the last active organization administrator.
- Store or return plaintext passwords after the create response.
- Store or return plaintext passwords after the password reset response.
- Include passwords, password hashes, reset tokens, or security stamps in audit metadata.
- Use development bootstrap endpoints as production user management.
- Rely on UI-only permission checks.

## Success Criteria

The feature is complete when:

- `/users` exists and is protected.
- Organization administrators can list organization users with roles and vehicle-group access.
- Organization administrators can create, edit, activate, and deactivate users.
- Organization administrators can assign fixed roles and vehicle-group access.
- Organization administrators can reset user passwords inside their organization.
- Signed-in users can change their own password with their current password.
- Unauthorized users cannot read or mutate user administration data.
- User changes are audited.
- `docs/user-manual.md`, `context.md`, and `docs/architecture-context.md` reflect the implemented workflow.
- Full build and test suite pass.

## Deferred

- Email invitation delivery.
- Forgot-password email flow.
- Mandatory password change on next sign-in.
- Global session invalidation after password reset/change.
- External OIDC/SAML administration.
- Custom permission matrix beyond fixed roles plus vehicle-group claims.
- Driver-to-user account linking.
- Bulk import/export.
- User activity log UI.
- Cross-organization super-admin console.

## Open Questions

1. Should first release use temporary passwords, email invitations, or both?
2. Should admin-created and admin-reset passwords require change on next sign-in?
3. Should password reset/change invalidate existing sessions?
4. Should `Organization Administrator` always imply all vehicle groups and clear group restrictions?
5. Should user create/edit require audit records before the first slice ships?
6. Should inactive users be blocked at sign-in immediately, or only hidden from new operations until sign-in hardening is added?
7. Should organization settings live on `/organization` or as a tab under `/users`?
