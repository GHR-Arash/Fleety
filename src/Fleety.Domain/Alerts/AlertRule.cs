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
    public const double MaximumSpeedThresholdKph = 400;
    public const int MaximumIdleThresholdSeconds = 86_400;
    public const int MaximumOfflineThresholdSeconds = 604_800;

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
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds,
        double? speedThresholdKph = null,
        int? idleThresholdSeconds = null,
        int? offlineThresholdSeconds = null)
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

        UpdateDetails(
            name,
            ruleType,
            severity,
            geofenceEventMode,
            suppressionWindowSeconds,
            vehicleGroupIds,
            speedThresholdKph,
            idleThresholdSeconds,
            offlineThresholdSeconds);

        UpdatedAt = CreatedAt;
    }

    public AlertRuleId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string RuleType { get; private set; } = AlertRuleTypes.GeofenceEvent;

    public string Severity { get; private set; } = AlertSeverities.Medium;

    public string GeofenceEventMode { get; private set; } = AlertRuleGeofenceEventModes.EnteredOrExited;

    public double? SpeedThresholdKph { get; private set; }

    public int? IdleThresholdSeconds { get; private set; }

    public int? OfflineThresholdSeconds { get; private set; }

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
        IReadOnlyCollection<VehicleGroupId> vehicleGroupIds,
        double? speedThresholdKph = null,
        int? idleThresholdSeconds = null,
        int? offlineThresholdSeconds = null)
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

        Name = TrimRequired(name, NameMaxLength, nameof(name));
        RuleType = ruleType;
        Severity = severity;
        GeofenceEventMode = ValidateGeofenceEventMode(ruleType, geofenceEventMode);
        SpeedThresholdKph = ValidateSpeedThreshold(ruleType, speedThresholdKph);
        IdleThresholdSeconds = ValidateIdleThreshold(ruleType, idleThresholdSeconds);
        OfflineThresholdSeconds = ValidateOfflineThreshold(ruleType, offlineThresholdSeconds);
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

    private static string ValidateGeofenceEventMode(string ruleType, string geofenceEventMode)
    {
        if (ruleType == AlertRuleTypes.GeofenceEvent && !AlertRuleGeofenceEventModes.IsSupported(geofenceEventMode))
        {
            throw new ArgumentException("Geofence event mode is not supported.", nameof(geofenceEventMode));
        }

        return ruleType == AlertRuleTypes.GeofenceEvent
            ? geofenceEventMode
            : AlertRuleGeofenceEventModes.EnteredOrExited;
    }

    private static double? ValidateSpeedThreshold(string ruleType, double? speedThresholdKph)
    {
        if (ruleType != AlertRuleTypes.Overspeed)
        {
            return null;
        }

        if (speedThresholdKph is null
            || !double.IsFinite(speedThresholdKph.Value)
            || speedThresholdKph.Value <= 0
            || speedThresholdKph.Value > MaximumSpeedThresholdKph)
        {
            throw new ArgumentOutOfRangeException(
                nameof(speedThresholdKph),
                $"Speed threshold must be greater than 0 and at most {MaximumSpeedThresholdKph} kph.");
        }

        return speedThresholdKph.Value;
    }

    private static int? ValidateIdleThreshold(string ruleType, int? idleThresholdSeconds)
    {
        if (ruleType != AlertRuleTypes.Idle)
        {
            return null;
        }

        if (idleThresholdSeconds is null or <= 0 or > MaximumIdleThresholdSeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(idleThresholdSeconds),
                $"Idle threshold must be greater than 0 and at most {MaximumIdleThresholdSeconds} seconds.");
        }

        return idleThresholdSeconds.Value;
    }

    private static int? ValidateOfflineThreshold(string ruleType, int? offlineThresholdSeconds)
    {
        if (ruleType != AlertRuleTypes.Offline)
        {
            return null;
        }

        if (offlineThresholdSeconds is null or <= 0 or > MaximumOfflineThresholdSeconds)
        {
            throw new ArgumentOutOfRangeException(
                nameof(offlineThresholdSeconds),
                $"Offline threshold must be greater than 0 and at most {MaximumOfflineThresholdSeconds} seconds.");
        }

        return offlineThresholdSeconds.Value;
    }
}
