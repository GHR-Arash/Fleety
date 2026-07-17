using Fleety.Application.Auditing;
using Fleety.Application.Authorization;
using Fleety.Application.Common;
using Fleety.Domain.Alerts;
using Fleety.Domain.Identity;

namespace Fleety.Application.Alerts;

public sealed class AlertActionService(
    ICurrentOrganizationContext currentOrganization,
    IAlertRepository alerts,
    IAlertReadRepository alertReads,
    IAuditWriter? auditWriter = null,
    IAlertAssigneeRepository? assignees = null)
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

    public Task<ApplicationResult<AlertDto>> AssignToMeAsync(
        Guid alertId,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(alertId, AlertAction.AssignToMe, cancellationToken);

    /// <summary>Assigns an alert to an active user in the current organization.</summary>
    public async Task<ApplicationResult<AlertDto>> AssignAsync(
        Guid alertId,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty)
        {
            return ApplicationResult<AlertDto>.Failure(ApplicationError.Validation("Assignee user is required."));
        }

        var assigneeId = new UserId(userId);
        if (assignees is not null
            && !await assignees.ExistsActiveAsync(currentOrganization.OrganizationId, assigneeId, cancellationToken))
        {
            return ApplicationResult<AlertDto>.Failure(ApplicationError.NotFound("Assignee user was not found."));
        }

        var alertResult = await GetAuthorizedAlertAsync(alertId, cancellationToken);
        if (!alertResult.IsSuccess)
        {
            return ApplicationResult<AlertDto>.Failure(alertResult.Error!);
        }

        var alert = alertResult.Value;
        var previousAssignee = alert.AssignedToUserId;
        alert.AssignTo(assigneeId, DateTimeOffset.UtcNow);
        if (alert.AssignedToUserId != previousAssignee)
        {
            await RecordAuditAsync(AuditActions.AlertAssigned, alert, cancellationToken);
            await alerts.SaveChangesAsync(cancellationToken);
            await auditWriter.SaveChangesAsync(cancellationToken);
        }

        return await ReadUpdatedAsync(alertId, cancellationToken);
    }

    public Task<ApplicationResult<AlertDto>> UnassignAsync(
        Guid alertId,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(alertId, AlertAction.Unassign, cancellationToken);

    public Task<ApplicationResult<AlertDto>> EscalateAsync(
        Guid alertId,
        CancellationToken cancellationToken = default) =>
        ChangeStatusAsync(alertId, AlertAction.Escalate, cancellationToken);

    public async Task<ApplicationResult<AlertDto>> AddNoteAsync(
        Guid alertId,
        string body,
        CancellationToken cancellationToken = default)
    {
        var alert = await GetAuthorizedAlertAsync(alertId, cancellationToken);
        if (!alert.IsSuccess)
        {
            return ApplicationResult<AlertDto>.Failure(alert.Error!);
        }

        try
        {
            alert.Value.AddNote(AlertNoteId.New(), currentOrganization.UserId, body, DateTimeOffset.UtcNow);
        }
        catch (ArgumentException exception)
        {
            return ApplicationResult<AlertDto>.Failure(ApplicationError.Validation(exception.Message));
        }

        await RecordAuditAsync(AuditActions.AlertNoteAdded, alert.Value, cancellationToken);
        await alerts.SaveChangesAsync(cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        return await ReadUpdatedAsync(alertId, cancellationToken);
    }

    private async Task<ApplicationResult<AlertDto>> ChangeStatusAsync(
        Guid alertId,
        AlertAction action,
        CancellationToken cancellationToken)
    {
        var alertResult = await GetAuthorizedAlertAsync(alertId, cancellationToken);
        if (!alertResult.IsSuccess)
        {
            return ApplicationResult<AlertDto>.Failure(alertResult.Error!);
        }

        var alert = alertResult.Value;
        var now = DateTimeOffset.UtcNow;
        var previousStatus = alert.Status;
        var previousAssignee = alert.AssignedToUserId;
        var previousEscalationLevel = alert.EscalationLevel;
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
        else if (action == AlertAction.Resolve)
        {
            alert.Resolve(currentOrganization.UserId, now);
        }
        else if (action == AlertAction.AssignToMe)
        {
            alert.AssignTo(currentOrganization.UserId, now);
        }
        else if (action == AlertAction.Unassign)
        {
            alert.Unassign(now);
        }
        else
        {
            try
            {
                alert.Escalate(currentOrganization.UserId, now);
            }
            catch (InvalidOperationException exception)
            {
                return ApplicationResult<AlertDto>.Failure(ApplicationError.Conflict(exception.Message));
            }
        }

        var changed = alert.Status != previousStatus
            || alert.AssignedToUserId != previousAssignee
            || alert.EscalationLevel != previousEscalationLevel;
        if (changed)
        {
            await RecordAuditAsync(
                action switch
                {
                    AlertAction.Acknowledge => AuditActions.AlertAcknowledged,
                    AlertAction.Resolve => AuditActions.AlertResolved,
                    AlertAction.AssignToMe => AuditActions.AlertAssigned,
                    AlertAction.Unassign => AuditActions.AlertUnassigned,
                    _ => AuditActions.AlertEscalated
                },
                alert,
                cancellationToken);
            await alerts.SaveChangesAsync(cancellationToken);
            await auditWriter.SaveChangesAsync(cancellationToken);
        }

        return await ReadUpdatedAsync(alertId, cancellationToken);
    }

    private async Task<ApplicationResult<Alert>> GetAuthorizedAlertAsync(
        Guid alertId,
        CancellationToken cancellationToken)
    {
        var existing = await alertReads.GetAsync(
            currentOrganization.OrganizationId.Value,
            alertId,
            cancellationToken);
        if (existing is null || !CanAccessVehicleGroup(existing.VehicleGroupId))
        {
            return ApplicationResult<Alert>.Failure(ApplicationError.NotFound("Alert was not found."));
        }

        var alert = await alerts.GetByIdAsync(
            currentOrganization.OrganizationId,
            new AlertId(alertId),
            cancellationToken);
        return alert is null
            ? ApplicationResult<Alert>.Failure(ApplicationError.NotFound("Alert was not found."))
            : ApplicationResult<Alert>.Success(alert);
    }

    private async Task<ApplicationResult<AlertDto>> ReadUpdatedAsync(
        Guid alertId,
        CancellationToken cancellationToken)
    {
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
                ["assignedToUserId"] = alert.AssignedToUserId?.Value,
                ["escalationLevel"] = alert.EscalationLevel,
                ["status"] = alert.Status
            },
            cancellationToken);
    }

    private enum AlertAction
    {
        Acknowledge,
        Resolve,
        AssignToMe,
        Unassign,
        Escalate
    }
}
