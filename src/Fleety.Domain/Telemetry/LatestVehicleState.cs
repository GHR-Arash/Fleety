using Fleety.Domain.Fleet;
using Fleety.Domain.Identity;

namespace Fleety.Domain.Telemetry;

public sealed class LatestVehicleState
{
    public const int StatusMaxLength = 40;

    private LatestVehicleState()
    {
    }

    public LatestVehicleState(TelemetryRecord telemetryRecord, string status, DateTimeOffset updatedAt)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);
        ValidateNonEmpty(telemetryRecord.OrganizationId.Value, nameof(telemetryRecord.OrganizationId));
        ValidateNonEmpty(telemetryRecord.VehicleId.Value, nameof(telemetryRecord.VehicleId));

        OrganizationId = telemetryRecord.OrganizationId;
        VehicleId = telemetryRecord.VehicleId;
        ApplyTelemetry(telemetryRecord, status, updatedAt);
    }

    public OrganizationId OrganizationId { get; private set; }

    public VehicleId VehicleId { get; private set; }

    public TelemetryRecordId LastTelemetryRecordId { get; private set; }

    public string Status { get; private set; } = LatestVehicleStateStatuses.Unknown;

    public DateTimeOffset DeviceTimestamp { get; private set; }

    public DateTimeOffset ReceivedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset StatusChangedAt { get; private set; }

    public double Latitude { get; private set; }

    public double Longitude { get; private set; }

    public double? SpeedKph { get; private set; }

    public double? HeadingDegrees { get; private set; }

    public bool? IgnitionOn { get; private set; }

    public bool IsStale { get; private set; }

    public bool ApplyTelemetry(TelemetryRecord telemetryRecord, string status, DateTimeOffset updatedAt)
    {
        ArgumentNullException.ThrowIfNull(telemetryRecord);
        ValidateNonEmpty(telemetryRecord.Id.Value, nameof(telemetryRecord.Id));

        if (telemetryRecord.OrganizationId != OrganizationId || telemetryRecord.VehicleId != VehicleId)
        {
            throw new ArgumentException("Telemetry record does not belong to this vehicle state.", nameof(telemetryRecord));
        }

        if (LastTelemetryRecordId == telemetryRecord.Id)
        {
            return false;
        }

        if (LastTelemetryRecordId.Value != Guid.Empty && telemetryRecord.DeviceTimestamp <= DeviceTimestamp)
        {
            return false;
        }

        LastTelemetryRecordId = telemetryRecord.Id;
        var normalizedStatus = TrimRequired(status, StatusMaxLength, nameof(status));
        if (Status != normalizedStatus)
        {
            StatusChangedAt = telemetryRecord.DeviceTimestamp;
        }

        Status = normalizedStatus;
        DeviceTimestamp = telemetryRecord.DeviceTimestamp;
        ReceivedAt = telemetryRecord.ReceivedAt;
        UpdatedAt = RequireTimestamp(updatedAt, nameof(updatedAt));
        Latitude = telemetryRecord.Latitude;
        Longitude = telemetryRecord.Longitude;
        SpeedKph = telemetryRecord.SpeedKph;
        HeadingDegrees = telemetryRecord.HeadingDegrees;
        IgnitionOn = telemetryRecord.IgnitionOn;
        IsStale = Status == LatestVehicleStateStatuses.Offline;

        return true;
    }

    public bool MarkOffline(DateTimeOffset updatedAt)
    {
        if (Status == LatestVehicleStateStatuses.Offline && IsStale)
        {
            return false;
        }

        Status = LatestVehicleStateStatuses.Offline;
        UpdatedAt = RequireTimestamp(updatedAt, nameof(updatedAt));
        StatusChangedAt = updatedAt;
        IsStale = true;

        return true;
    }

    private static void ValidateNonEmpty(Guid value, string parameterName)
    {
        if (value == Guid.Empty)
        {
            throw new ArgumentException("ID cannot be empty.", parameterName);
        }
    }

    private static DateTimeOffset RequireTimestamp(DateTimeOffset value, string parameterName)
    {
        if (value == default)
        {
            throw new ArgumentException("Timestamp is required.", parameterName);
        }

        return value;
    }

    private static string TrimRequired(string value, int maxLength, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentOutOfRangeException(parameterName, $"Value cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }
}
