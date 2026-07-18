using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Common;

namespace Fleety.Application.Identity;

public sealed class OrganizationSettingsService(
    ICurrentOrganizationContext currentOrganization,
    IOrganizationSettingsRepository organizations,
    IAuditWriter? auditWriter = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;

    public async Task<ApplicationResult<OrganizationSettingsDto>> GetAsync(
        CancellationToken cancellationToken = default)
    {
        var settings = await organizations.GetAsync(currentOrganization.OrganizationId, cancellationToken);
        return settings is null
            ? ApplicationResult<OrganizationSettingsDto>.Failure(ApplicationError.NotFound("Organization was not found."))
            : ApplicationResult<OrganizationSettingsDto>.Success(settings);
    }

    public async Task<ApplicationResult<OrganizationSettingsDto>> UpdateAsync(
        UpdateOrganizationSettingsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!currentOrganization.Roles.Contains(FleetyRoles.OrganizationAdministrator))
        {
            return ApplicationResult<OrganizationSettingsDto>.Failure(
                ApplicationError.Forbidden("Organization administrator access is required."));
        }

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.DefaultTimezone))
        {
            return ApplicationResult<OrganizationSettingsDto>.Failure(
                ApplicationError.Validation("Organization name and timezone are required."));
        }

        if (!OrganizationTimeZoneService.IsValidTimezone(request.DefaultTimezone))
        {
            return ApplicationResult<OrganizationSettingsDto>.Failure(
                ApplicationError.Validation("Organization timezone is not recognized by the host system."));
        }

        var settings = await organizations.UpdateAsync(
            currentOrganization.OrganizationId,
            request.Name,
            request.DefaultTimezone,
            cancellationToken);
        if (settings is null)
        {
            return ApplicationResult<OrganizationSettingsDto>.Failure(ApplicationError.NotFound("Organization was not found."));
        }

        await auditWriter.RecordAsync(
            AuditActions.OrganizationUpdated,
            AuditTargetTypes.Organization,
            settings.OrganizationId,
            new Dictionary<string, object?>
            {
                ["name"] = settings.Name,
                ["defaultTimezone"] = settings.DefaultTimezone
            },
            cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        return ApplicationResult<OrganizationSettingsDto>.Success(settings);
    }
}
