using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Alerts;

public sealed class AlertRule
{
    public const int NameMaxLength = 160;
    public const int RuleTypeMaxLength = 80;
    public const int SeverityMaxLength = 40;
    public const int StatusMaxLength = 40;
    public const int GeofenceEventModeMaxLength = 40;
    public const int MaximumSuppressionWindowSeconds = 2_592_000;

    private readonly List<AlertRuleVehicleGroupAssignment> vehicleGroupAssignments = [];

    private AlertRule()
    {
    }

    public AlertRule(
        AlertRuleId id,
        OrganizationId organizationId,
        string name,
        string ruleType,
        string severity,
        string geofenceEventMode,
        int suppressionWindowSeconds,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Alert rule ID cannot be empty.", nameof(id));
        }

        Id = id;
        OrganizationId = organizationId;
        Status = AlertRuleStatuses.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;

        UpdateDetails(name, ruleType, severity, geofenceEventMode, suppressionWindowSeconds, vehicleGroupIds);

        UpdatedAt = CreatedAt;
    }

    public AlertRuleId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string RuleType { get; private set; } = AlertRuleTypes.GeofenceEvent;

    public string Severity { get; private set; } = AlertSeverities.Medium;

    public string GeofenceEventMode { get; private set; } = AlertRuleGeofenceEventModes.EnteredOrExited;

    public int SuppressionWindowSeconds { get; private set; }

    public string Status { get; private set; } = AlertRuleStatuses.Active;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }

    public bool IsArchived => Status == AlertRuleStatuses.Archived;

    public IReadOnlyCollection<AlertRuleVehicleGroupAssignment> VehicleGroupAssignments =>
        vehicleGroupAssignments.AsReadOnly();

    public void UpdateDetails(
        string name,
        string ruleType,
        string severity,
        string geofenceEventMode,
        int suppressionWindowSeconds,
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        if (IsArchived)
        {
            throw new InvalidOperationException("Archived alert rules cannot be updated.");
        }

        if (!AlertRuleTypes.IsSupported(ruleType))
        {
            throw new ArgumentException("Alert rule type is not supported.", nameof(ruleType));
        }

        if (!AlertSeverities.IsSupported(severity))
        {
            throw new ArgumentException("Alert rule severity is not supported.", nameof(severity));
        }

        if (!AlertRuleGeofenceEventModes.IsSupported(geofenceEventMode))
        {
            throw new ArgumentException("Geofence event mode is not supported.", nameof(geofenceEventMode));
        }

        Name = TrimRequired(name, NameMaxLength, nameof(name));
        RuleType = ruleType;
        Severity = severity;
        GeofenceEventMode = geofenceEventMode;
        SuppressionWindowSeconds = ValidateSuppressionWindow(suppressionWindowSeconds);
        ReplaceVehicleGroups(vehicleGroupIds);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void ChangeStatus(string status)
    {
        if (!AlertRuleStatuses.IsSupported(status))
        {
            throw new ArgumentException("Alert rule status is not supported.", nameof(status));
        }

        if (status == AlertRuleStatuses.Archived)
        {
            Archive();
            return;
        }

        if (IsArchived)
        {
            throw new InvalidOperationException("Archived alert rules cannot change status.");
        }

        Status = status;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Archive()
    {
        if (IsArchived)
        {
            return;
        }

        Status = AlertRuleStatuses.Archived;
        ArchivedAt = DateTimeOffset.UtcNow;
        UpdatedAt = ArchivedAt.Value;
    }

    private void ReplaceVehicleGroups(IReadOnlyCollection<VehicleGroupId> vehicleGroupIds)
    {
        if (vehicleGroupIds.Count == 0)
        {
            throw new ArgumentException("At least one vehicle group is required.", nameof(vehicleGroupIds));
        }

        vehicleGroupAssignments.Clear();
        vehicleGroupAssignments.AddRange(vehicleGroupIds
            .Distinct()
            .Select(vehicleGroupId => new AlertRuleVehicleGroupAssignment(Id, vehicleGroupId)));
    }

    private static string TrimRequired(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException($"{parameterName} cannot exceed {maxLength} characters.", parameterName);
        }

        return trimmed;
    }

    private static int ValidateSuppressionWindow(int value)
    {
        if (value is < 0 or > MaximumSuppressionWindowSeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(value),
                $"Suppression window must be between 0 and {MaximumSuppressionWindowSeconds} seconds.");
        }

        return value;
    }
}
