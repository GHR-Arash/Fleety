using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Domain.Alerts;

namespace Fleety.Application.Alerts;

public sealed class AlertActionService(
    ICurrentOrganizationContext currentOrganization,
    IAlertRepository alerts,
    IAlertReadRepository alertReads,
    IAuditWriter? auditWriter = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;

    public Task<ApplicationResult<AlertDto>> AcknowledgeAsync(
        Guid alertId,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(alertId, AlertAction.Acknowledge, cancellationToken);

    public Task<ApplicationResult<AlertDto>> ResolveAsync(
        Guid alertId,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(alertId, AlertAction.Resolve, cancellationToken);

    private async Task<ApplicationResult<AlertDto>> ChangeStatusAsync(
        Guid alertId,
        AlertAction action,
        CancellationToken cancellationToken)
    {
        var existing = await alertReads.GetAsync(
            currentOrganization.OrganizationId.Value,
            alertId,
            cancellationToken);
        if (existing is null || !CanAccessVehicleGroup(existing.VehicleGroupId))
        {
            return ApplicationResult<AlertDto>.Failure(ApplicationError.NotFound("Alert was not found."));
        }

        var alert = await alerts.GetByIdAsync(
            currentOrganization.OrganizationId,
            new AlertId(alertId),
            cancellationToken);
        if (alert is null)
        {
            return ApplicationResult<AlertDto>.Failure(ApplicationError.NotFound("Alert was not found."));
        }

        var now = DateTimeOffset.UtcNow;
        var previousStatus = alert.Status;
        if (action == AlertAction.Acknowledge)
        {
            try
            {
                alert.Acknowledge(currentOrganization.UserId, now);
            }
            catch (InvalidOperationException exception)
            {
                return ApplicationResult<AlertDto>.Failure(ApplicationError.Conflict(exception.Message));
            }
        }
        else
        {
            alert.Resolve(currentOrganization.UserId, now);
        }

        if (alert.Status != previousStatus)
        {
            await RecordAuditAsync(
                action == AlertAction.Acknowledge
                    ? AuditActions.AlertAcknowledged
                    : AuditActions.AlertResolved,
                alert,
                cancellationToken);
            await alerts.SaveChangesAsync(cancellationToken);
            await auditWriter.SaveChangesAsync(cancellationToken);
        }

        var updated = await alertReads.GetAsync(
            currentOrganization.OrganizationId.Value,
            alertId,
            cancellationToken);
        return ApplicationResult<AlertDto>.Success(AlertListService.ToDto(updated!));
    }

    private bool CanAccessVehicleGroup(Guid vehicleGroupId)
    {
        return currentOrganization.VehicleGroupIds.Count == 0
            || currentOrganization.VehicleGroupIds.Contains(vehicleGroupId);
    }

    private Task RecordAuditAsync(
        string action,
        Alert alert,
        CancellationToken cancellationToken)
    {
        return auditWriter.RecordAsync(
            action,
            AuditTargetTypes.Alert,
            alert.Id.Value,
            new Dictionary<string, object?>
            {
                ["vehicleId"] = alert.VehicleId.Value,
                ["vehicleGroupId"] = alert.VehicleGroupId.Value,
                ["sourceType"] = alert.SourceType,
                ["sourceEventId"] = alert.SourceEventId,
                ["status"] = alert.Status
            },
            cancellationToken);
    }

    private enum AlertAction
    {
        Acknowledge,
        Resolve
    }
}
