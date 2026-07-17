using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Application.Fleet;
using Fleety.Domain.Alerts;
using Fleety.Domain.Fleet;

namespace Fleety.Application.Alerts;

public sealed class AlertRuleService(
    ICurrentOrganizationContext currentOrganization,
    IAlertRuleRepository alertRules,
    IVehicleGroupRepository vehicleGroups)
{
    public async Task<IReadOnlyCollection<AlertRuleDto>> ListAsync(
        CancellationToken cancellationToken = default)
    {
        var results = await alertRules.ListNonArchivedByOrganizationAsync(
            currentOrganization.OrganizationId,
            cancellationToken);

        return results
            .Where(CanAccessRule)
            .OrderBy(rule => rule.Name, StringComparer.OrdinalIgnoreCase)
            .Select(ToDto)
            .ToArray();
    }

    public async Task<ApplicationResult<AlertRuleDto>> GetAsync(
        Guid alertRuleId,
        CancellationToken cancellationToken = default)
    {
        var alertRule = await alertRules.GetByIdAsync(
            currentOrganization.OrganizationId,
            new AlertRuleId(alertRuleId),
            cancellationToken);

        return alertRule is null || alertRule.IsArchived || !CanAccessRule(alertRule)
            ? ApplicationResult<AlertRuleDto>.Failure(ApplicationError.NotFound("Alert rule was not found."))
            : ApplicationResult<AlertRuleDto>.Success(ToDto(alertRule));
    }

    public async Task<ApplicationResult<AlertRuleDto>> CreateAsync(
        CreateAlertRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var vehicleGroupIdsResult = await ValidateVehicleGroupIdsAsync(
            request.VehicleGroupIds,
            cancellationToken);
        if (!vehicleGroupIdsResult.IsSuccess)
        {
            return ApplicationResult<AlertRuleDto>.Failure(vehicleGroupIdsResult.Error!);
        }

        AlertRule alertRule;
        try
        {
            alertRule = new AlertRule(
                AlertRuleId.New(),
                currentOrganization.OrganizationId,
                request.Name,
                request.RuleType,
                request.Severity,
                request.GeofenceEventMode,
                request.SuppressionWindowSeconds,
                vehicleGroupIdsResult.Value,
                request.SpeedThresholdKph,
                request.IdleThresholdSeconds,
                request.OfflineThresholdSeconds);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<AlertRuleDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await alertRules.AddAsync(alertRule, cancellationToken);
        await alertRules.SaveChangesAsync(cancellationToken);

        return ApplicationResult<AlertRuleDto>.Success(ToDto(alertRule));
    }

    public async Task<ApplicationResult<AlertRuleDto>> UpdateAsync(
        UpdateAlertRuleRequest request,
        CancellationToken cancellationToken = default)
    {
        var alertRule = await alertRules.GetByIdAsync(
            currentOrganization.OrganizationId,
            new AlertRuleId(request.AlertRuleId),
            cancellationToken);
        if (alertRule is null || alertRule.IsArchived || !CanAccessRule(alertRule))
        {
            return ApplicationResult<AlertRuleDto>.Failure(ApplicationError.NotFound("Alert rule was not found."));
        }

        var vehicleGroupIdsResult = await ValidateVehicleGroupIdsAsync(
            request.VehicleGroupIds,
            cancellationToken);
        if (!vehicleGroupIdsResult.IsSuccess)
        {
            return ApplicationResult<AlertRuleDto>.Failure(vehicleGroupIdsResult.Error!);
        }

        try
        {
            alertRule.UpdateDetails(
                request.Name,
                request.RuleType,
                request.Severity,
                request.GeofenceEventMode,
                request.SuppressionWindowSeconds,
                vehicleGroupIdsResult.Value,
                request.SpeedThresholdKph,
                request.IdleThresholdSeconds,
                request.OfflineThresholdSeconds);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<AlertRuleDto>.Failure(ApplicationError.Validation(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return ApplicationResult<AlertRuleDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await alertRules.SaveChangesAsync(cancellationToken);

        return ApplicationResult<AlertRuleDto>.Success(ToDto(alertRule));
    }

    public async Task<ApplicationResult<AlertRuleDto>> ChangeStatusAsync(
        ChangeAlertRuleStatusRequest request,
        CancellationToken cancellationToken = default)
    {
        var alertRule = await alertRules.GetByIdAsync(
            currentOrganization.OrganizationId,
            new AlertRuleId(request.AlertRuleId),
            cancellationToken);
        if (alertRule is null || alertRule.IsArchived || !CanAccessRule(alertRule))
        {
            return ApplicationResult<AlertRuleDto>.Failure(ApplicationError.NotFound("Alert rule was not found."));
        }

        if (request.Status is not (AlertRuleStatuses.Active or AlertRuleStatuses.Inactive or AlertRuleStatuses.Archived))
        {
            return ApplicationResult<AlertRuleDto>.Failure(
                ApplicationError.Validation("Alert rule status must be Active, Inactive, or Archived."));
        }

        try
        {
            alertRule.ChangeStatus(request.Status);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<AlertRuleDto>.Failure(ApplicationError.Validation(exception.Message));
        }
        catch (InvalidOperationException exception)
        {
            return ApplicationResult<AlertRuleDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await alertRules.SaveChangesAsync(cancellationToken);

        return ApplicationResult<AlertRuleDto>.Success(ToDto(alertRule));
    }

    private async Task<ApplicationResult<IReadOnlyCollection<VehicleGroupId>>> ValidateVehicleGroupIdsAsync(
        IReadOnlyCollection<Guid> requestedVehicleGroupIds,
        CancellationToken cancellationToken)
    {
        if (requestedVehicleGroupIds.Count == 0)
        {
            return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Failure(
                ApplicationError.Validation("At least one vehicle group is required."));
        }

        var vehicleGroupIds = requestedVehicleGroupIds
            .Distinct()
            .Select(vehicleGroupId => new VehicleGroupId(vehicleGroupId))
            .ToArray();

        if (currentOrganization.VehicleGroupIds.Count > 0
            && vehicleGroupIds.Any(vehicleGroupId => !currentOrganization.VehicleGroupIds.Contains(vehicleGroupId.Value)))
        {
            return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Failure(
                ApplicationError.NotFound("Vehicle group was not found."));
        }

        foreach (var vehicleGroupId in vehicleGroupIds)
        {
            var vehicleGroup = await vehicleGroups.GetByIdAsync(
                currentOrganization.OrganizationId,
                vehicleGroupId,
                cancellationToken);
            if (vehicleGroup is null)
            {
                return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Failure(
                    ApplicationError.Validation("Vehicle group was not found."));
            }
        }

        return ApplicationResult<IReadOnlyCollection<VehicleGroupId>>.Success(vehicleGroupIds);
    }

    private bool CanAccessRule(AlertRule alertRule)
    {
        return currentOrganization.VehicleGroupIds.Count == 0
            || alertRule.VehicleGroupAssignments.Any(assignment =>
                currentOrganization.VehicleGroupIds.Contains(assignment.VehicleGroupId.Value));
    }

    private static AlertRuleDto ToDto(AlertRule alertRule) =>
        new(
            alertRule.Id.Value,
            alertRule.OrganizationId.Value,
            alertRule.Name,
            alertRule.RuleType,
            alertRule.Severity,
            alertRule.GeofenceEventMode,
            alertRule.SpeedThresholdKph,
            alertRule.IdleThresholdSeconds,
            alertRule.OfflineThresholdSeconds,
            alertRule.SuppressionWindowSeconds,
            alertRule.Status,
            alertRule.VehicleGroupAssignments
                .Select(assignment => assignment.VehicleGroupId.Value)
                .ToArray(),
            alertRule.CreatedAt,
            alertRule.UpdatedAt,
            alertRule.ArchivedAt);
}
