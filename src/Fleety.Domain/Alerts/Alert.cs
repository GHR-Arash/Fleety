using Fleety.Domain.Fleet;
using Fleety.Domain.Geofences;
using Fleety.Domain.Identity;
using Fleety.Domain.Telemetry;

namespace Fleety.Domain.Alerts;

public sealed class Alert
{
    public const int SourceTypeMaxLength = 80;
    public const int TitleMaxLength = 200;
    public const int SeverityMaxLength = 40;
    public const int StatusMaxLength = 40;

    private readonly List<AlertNote> notes = [];

    private Alert()
    {
    }

    public Alert(
        AlertId id,
        OrganizationId organizationId,
        VehicleId vehicleId,
        VehicleGroupId vehicleGroupId,
        string sourceType,
        Guid sourceEventId,
        GeofenceId? geofenceId,
        TelemetryRecordId? sourceTelemetryRecordId,
        string title,
        string severity,
        DateTimeOffset occurredAt,
        double? latitude,
        double? longitude,
        DateTimeOffset createdAt,
        AlertRuleId? alertRuleId = null)
    {
        if (id.Value == Guid.Empty)
        {
            throw new ArgumentException("Alert ID cannot be empty.", nameof(id));
        }

        if (!AlertSourceTypes.IsSupported(sourceType))
        {
            throw new ArgumentException("Alert source type is not supported.", nameof(sourceType));
        }

        if (sourceEventId == Guid.Empty)
        {
            throw new ArgumentException("Source event ID cannot be empty.", nameof(sourceEventId));
        }

        if (!AlertSeverities.IsSupported(severity))
        {
            throw new ArgumentException("Alert severity is not supported.", nameof(severity));
        }

        if (occurredAt == default)
        {
            throw new ArgumentException("Alert occurrence timestamp is required.", nameof(occurredAt));
        }

        if (createdAt == default)
        {
            throw new ArgumentException("Alert creation timestamp is required.", nameof(createdAt));
        }

        Id = id;
        OrganizationId = organizationId;
        VehicleId = vehicleId;
        VehicleGroupId = vehicleGroupId;
        SourceType = sourceType;
        SourceEventId = sourceEventId;
        AlertRuleId = alertRuleId;
        GeofenceId = geofenceId;
        SourceTelemetryRecordId = sourceTelemetryRecordId;
        Title = TrimRequired(title, TitleMaxLength, nameof(title));
        Severity = severity;
        Status = AlertStatuses.Open;
        OccurredAt = occurredAt;
        Latitude = latitude is null ? null : ValidateLatitude(latitude.Value);
        Longitude = longitude is null ? null : ValidateLongitude(longitude.Value);
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    public AlertId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public VehicleId VehicleId { get; private set; }

    public VehicleGroupId VehicleGroupId { get; private set; }

    public string SourceType { get; private set; } = string.Empty;

    public Guid SourceEventId { get; private set; }

    public AlertRuleId? AlertRuleId { get; private set; }

    public GeofenceId? GeofenceId { get; private set; }

    public TelemetryRecordId? SourceTelemetryRecordId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public string Severity { get; private set; } = AlertSeverities.Medium;

    public string Status { get; private set; } = AlertStatuses.Open;

    public DateTimeOffset OccurredAt { get; private set; }

    public double? Latitude { get; private set; }

    public double? Longitude { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? AcknowledgedAt { get; private set; }

    public UserId? AcknowledgedByUserId { get; private set; }

    public DateTimeOffset? ResolvedAt { get; private set; }

    public UserId? ResolvedByUserId { get; private set; }

    public UserId? AssignedToUserId { get; private set; }

    public DateTimeOffset? AssignedAt { get; private set; }

    public int EscalationLevel { get; private set; }

    public DateTimeOffset? EscalatedAt { get; private set; }

    public UserId? EscalatedByUserId { get; private set; }

    public IReadOnlyCollection<AlertNote> Notes => notes.AsReadOnly();

    public void AssignTo(UserId userId, DateTimeOffset assignedAt)
    {
        if (assignedAt == default)
        {
            throw new ArgumentException("Assignment timestamp is required.", nameof(assignedAt));
        }

        if (AssignedToUserId == userId)
        {
            return;
        }

        AssignedToUserId = userId;
        AssignedAt = assignedAt;
        UpdatedAt = assignedAt;
    }

    public void Unassign(DateTimeOffset unassignedAt)
    {
        if (unassignedAt == default)
        {
            throw new ArgumentException("Unassignment timestamp is required.", nameof(unassignedAt));
        }

        if (AssignedToUserId is null)
        {
            return;
        }

        AssignedToUserId = null;
        AssignedAt = null;
        UpdatedAt = unassignedAt;
    }

    public AlertNote AddNote(AlertNoteId noteId, UserId authorUserId, string body, DateTimeOffset createdAt)
    {
        var note = new AlertNote(noteId, Id, authorUserId, body, createdAt);
        notes.Add(note);
        UpdatedAt = createdAt;
        return note;
    }

    public void Escalate(UserId userId, DateTimeOffset escalatedAt)
    {
        if (Status == AlertStatuses.Resolved)
        {
            throw new InvalidOperationException("Resolved alerts cannot be escalated.");
        }

        if (escalatedAt == default)
        {
            throw new ArgumentException("Escalation timestamp is required.", nameof(escalatedAt));
        }

        if (EscalationLevel > 0)
        {
            return;
        }

        EscalationLevel = 1;
        EscalatedAt = escalatedAt;
        EscalatedByUserId = userId;
        UpdatedAt = escalatedAt;
    }

    public void Acknowledge(UserId userId, DateTimeOffset acknowledgedAt)
    {
        if (Status == AlertStatuses.Resolved)
        {
            throw new InvalidOperationException("Resolved alerts cannot be acknowledged.");
        }

        if (Status == AlertStatuses.Acknowledged)
        {
            return;
        }

        if (acknowledgedAt == default)
        {
            throw new ArgumentException("Acknowledgement timestamp is required.", nameof(acknowledgedAt));
        }

        Status = AlertStatuses.Acknowledged;
        AcknowledgedAt = acknowledgedAt;
        AcknowledgedByUserId = userId;
        UpdatedAt = acknowledgedAt;
    }

    public void Resolve(UserId userId, DateTimeOffset resolvedAt)
    {
        if (Status == AlertStatuses.Resolved)
        {
            return;
        }

        if (resolvedAt == default)
        {
            throw new ArgumentException("Resolution timestamp is required.", nameof(resolvedAt));
        }

        Status = AlertStatuses.Resolved;
        ResolvedAt = resolvedAt;
        ResolvedByUserId = userId;
        UpdatedAt = resolvedAt;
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

    private static double ValidateLatitude(double value)
    {
        if (!double.IsFinite(value) || value is < -90 or > 90)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Latitude must be between -90 and 90.");
        }

        return value;
    }

    private static double ValidateLongitude(double value)
    {
        if (!double.IsFinite(value) || value is < -180 or > 180)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Longitude must be between -180 and 180.");
        }

        return value;
    }
}
