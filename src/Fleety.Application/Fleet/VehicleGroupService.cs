using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Domain.Fleet;

namespace Fleety.Application.Fleet;

public sealed class VehicleGroupService(
    ICurrentOrganizationContext currentOrganization,
    IVehicleGroupRepository vehicleGroups,
    IAuditWriter? auditWriter = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;

    public async Task<ApplicationResult<VehicleGroupDto>> CreateAsync(
        CreateVehicleGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateName(request.Name);
        if (validationError is not null)
        {
            return ApplicationResult<VehicleGroupDto>.Failure(validationError);
        }

        var name = request.Name.Trim();
        if (await vehicleGroups.ExistsByNameAsync(
                currentOrganization.OrganizationId,
                name,
                excludedVehicleGroupId: null,
                cancellationToken))
        {
            return ApplicationResult<VehicleGroupDto>.Failure(
                ApplicationError.Conflict("A vehicle group with this name already exists."));
        }

        var vehicleGroup = new VehicleGroup(
            VehicleGroupId.New(),
            currentOrganization.OrganizationId,
            name,
            request.Description);

        await vehicleGroups.AddAsync(vehicleGroup, cancellationToken);
        await auditWriter.RecordAsync(
            AuditActions.VehicleGroupCreated,
            AuditTargetTypes.VehicleGroup,
            vehicleGroup.Id.Value,
            new Dictionary<string, object?>
            {
                ["name"] = vehicleGroup.Name,
                ["status"] = vehicleGroup.Status
            },
            cancellationToken);
        await vehicleGroups.SaveChangesAsync(cancellationToken);

        return ApplicationResult<VehicleGroupDto>.Success(ToDto(vehicleGroup));
    }

    public async Task<IReadOnlyCollection<VehicleGroupDto>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var groups = await vehicleGroups.ListByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);

        return groups
            .OrderBy(group => group.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToArray();
    }

    public async Task<ApplicationResult<VehicleGroupDto>> UpdateAsync(
        UpdateVehicleGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateName(request.Name);
        if (validationError is not null)
        {
            return ApplicationResult<VehicleGroupDto>.Failure(validationError);
        }

        var vehicleGroup = await vehicleGroups.GetByIdAsync(
            currentOrganization.OrganizationId,
            new VehicleGroupId(request.VehicleGroupId),
            cancellationToken);

        if (vehicleGroup is null)
        {
            return ApplicationResult<VehicleGroupDto>.Failure(
                ApplicationError.NotFound("Vehicle group was not found."));
        }

        var name = request.Name.Trim();
        if (await vehicleGroups.ExistsByNameAsync(
                currentOrganization.OrganizationId,
                name,
                vehicleGroup.Id,
                cancellationToken))
        {
            return ApplicationResult<VehicleGroupDto>.Failure(
                ApplicationError.Conflict("A vehicle group with this name already exists."));
        }

        vehicleGroup.UpdateDetails(name, request.Description);
        await auditWriter.RecordAsync(
            AuditActions.VehicleGroupUpdated,
            AuditTargetTypes.VehicleGroup,
            vehicleGroup.Id.Value,
            new Dictionary<string, object?>
            {
                ["name"] = vehicleGroup.Name,
                ["status"] = vehicleGroup.Status
            },
            cancellationToken);
        await vehicleGroups.SaveChangesAsync(cancellationToken);

        return ApplicationResult<VehicleGroupDto>.Success(ToDto(vehicleGroup));
    }

    private static ApplicationError? ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return ApplicationError.Validation("Vehicle group name is required.");
        }

        return name.Trim().Length > VehicleGroup.NameMaxLength
            ? ApplicationError.Validation(
                $"Vehicle group name cannot exceed {VehicleGroup.NameMaxLength} characters.")
            : null;
    }

    private static VehicleGroupDto ToDto(VehicleGroup vehicleGroup) =>
        new(
            vehicleGroup.Id.Value,
            vehicleGroup.OrganizationId.Value,
            vehicleGroup.Name,
            vehicleGroup.Description,
            vehicleGroup.Status,
            vehicleGroup.CreatedAt,
            vehicleGroup.UpdatedAt);
}
