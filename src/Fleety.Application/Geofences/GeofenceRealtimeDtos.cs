using Fleety.Domain.Geofences;

namespace Fleety.Application.Geofences;

public sealed record GeofenceEventOccurred(
    Guid EventId,
    Guid OrganizationId,
    Guid VehicleId,
    Guid VehicleGroupId,
    string? PlateNumber,
    Guid GeofenceId,
    string GeofenceName,
    string GeofenceCategory,
    string EventType,
    DateTimeOffset OccurredAt,
    Guid SourceTelemetryRecordId,
    double Latitude,
    double Longitude);

public interface IGeofenceEventPublisher
{
    Task PublishGeofenceEventsAsync(
        IReadOnlyCollection<GeofenceEvent> events,
        CancellationToken cancellationToken);
}

public sealed class NullGeofenceEventPublisher : IGeofenceEventPublisher
{
    public static NullGeofenceEventPublisher Instance { get; } = new();

    private NullGeofenceEventPublisher()
    {
    }

    public Task PublishGeofenceEventsAsync(
        IReadOnlyCollection<GeofenceEvent> events,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
