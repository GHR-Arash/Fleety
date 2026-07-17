namespace Fleety.Application.Alerts;

public sealed record AlertRuleDto(
    Guid Id,
    Guid OrganizationId,
    string Name,
    string RuleType,
    string Severity,
    string GeofenceEventMode,
    double? SpeedThresholdKph,
    int? IdleThresholdSeconds,
    int? OfflineThresholdSeconds,
    int SuppressionWindowSeconds,
    string Status,
    IReadOnlyCollection<Guid> VehicleGroupIds,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? ArchivedAt);

public sealed record CreateAlertRuleRequest(
    string Name,
    string RuleType,
    string Severity,
    string GeofenceEventMode,
    double? SpeedThresholdKph,
    int? IdleThresholdSeconds,
    int? OfflineThresholdSeconds,
    int SuppressionWindowSeconds,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record UpdateAlertRuleRequest(
    Guid AlertRuleId,
    string Name,
    string RuleType,
    string Severity,
    string GeofenceEventMode,
    double? SpeedThresholdKph,
    int? IdleThresholdSeconds,
    int? OfflineThresholdSeconds,
    int SuppressionWindowSeconds,
    IReadOnlyCollection<Guid> VehicleGroupIds);

public sealed record ChangeAlertRuleStatusRequest(Guid AlertRuleId, string Status);
