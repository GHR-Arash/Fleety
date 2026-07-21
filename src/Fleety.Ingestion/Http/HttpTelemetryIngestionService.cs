using Fleety.Application.Fleet;
using Fleety.Application.Alerts;
using Fleety.Application.Geofences;
using Fleety.Application.LiveTracking;
using Fleety.Application.Operations;
using Fleety.Application.Telemetry;
using Fleety.Application.Trips;
using Fleety.Domain.Fleet;
using Fleety.Domain.Telemetry;

namespace Fleety.Ingestion.Http;

public sealed class HttpTelemetryIngestionService(
    ITrackingDeviceRepository devices,
    ITrackingDeviceSecretService secrets,
    IDeviceAssignmentRepository assignments,
    ITelemetryRecordRepository telemetryRecords,
    ILatestVehicleStateProcessor latestVehicleStates,
    ITripProcessor trips,
    IGeofenceProcessor geofences,
    IDriverAssignmentRepository driverAssignments,
    ILiveTrackingUpdatePublisher liveTrackingUpdates,
    IGeofenceEventPublisher geofenceEvents,
    IGeofenceAlertCreator geofenceAlerts,
    IOverspeedAlertCreator overspeedAlerts,
    IIdleAlertCreator idleAlerts,
    IOperationalTelemetryMetrics metrics,
    HttpTelemetryValidator validator)
{
    private const string LatestVehicleStateStage = "LatestVehicleState";
    private const string DriverAssignmentStage = "DriverAssignmentLookup";
    private const string TripStage = "TripProcessing";
    private const string OverspeedAlertStage = "OverspeedAlertCreation";
    private const string IdleAlertStage = "IdleAlertCreation";
    private const string GeofenceStage = "GeofenceProcessing";
    private const string GeofenceAlertStage = "GeofenceAlertCreation";
    private const string GeofencePublishStage = "GeofenceEventPublishing";
    private const string LiveTrackingPublishStage = "LiveTrackingPublishing";

    public async Task<TelemetryIngestionResult> IngestAsync(
        HttpTelemetryRequest request,
        string? authorizationHeader,
        string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var deviceKey = ParseDeviceKey(authorizationHeader);
        if (deviceKey is null)
        {
            return TelemetryIngestionResult.Unauthorized("DeviceKey credentials are required.");
        }

        if (string.IsNullOrWhiteSpace(request.DeviceId))
        {
            return TelemetryIngestionResult.BadRequest("Device ID is required.");
        }

        var candidates = await devices.ListByExternalDeviceIdAsync(
            request.DeviceId!,
            cancellationToken);

        var device = candidates.SingleOrDefault(candidate =>
            secrets.VerifySecret(deviceKey, candidate.SecretHash));

        if (device is null)
        {
            return TelemetryIngestionResult.Unauthorized("Device credentials are invalid.");
        }

        if (device.IsArchived || device.Status != TrackingDeviceStatuses.Active)
        {
            return TelemetryIngestionResult.Forbidden("Tracking device is not active.");
        }

        var validationResult = validator.Validate(request, idempotencyKey, now);
        if (validationResult is not null)
        {
            return validationResult;
        }

        var assignment = await assignments.GetActiveByDeviceAsync(
            device.OrganizationId,
            device.Id,
            cancellationToken);

        if (assignment is null)
        {
            return TelemetryIngestionResult.Unprocessable(
                "Tracking device must be assigned to a vehicle before telemetry is accepted.");
        }

        if (await telemetryRecords.ExistsByIdempotencyKeyAsync(
                device.OrganizationId,
                device.Id,
                idempotencyKey!,
                cancellationToken))
        {
            return TelemetryIngestionResult.Conflict("Telemetry with this idempotency key already exists.");
        }

        var telemetryRecord = new TelemetryRecord(
            TelemetryRecordId.New(),
            device.OrganizationId,
            assignment.VehicleId,
            device.Id,
            idempotencyKey!,
            request.Timestamp!.Value,
            now,
            request.Latitude!.Value,
            request.Longitude!.Value,
            request.AccuracyMeters,
            request.SpeedKph,
            request.HeadingDegrees,
            request.AltitudeMeters,
            request.IgnitionOn,
            request.OdometerMeters,
            request.EngineHoursSeconds);

        await telemetryRecords.AddAsync(telemetryRecord, cancellationToken);
        await telemetryRecords.SaveChangesAsync(cancellationToken);
        var latestVehicleState = await RunProcessingStageAsync(
            LatestVehicleStateStage,
            () => latestVehicleStates.ApplyTelemetryAsync(telemetryRecord, cancellationToken));
        var driverAssignment = await RunProcessingStageAsync(
            DriverAssignmentStage,
            () => driverAssignments.GetActiveByVehicleAsync(
                device.OrganizationId,
                assignment.VehicleId,
                cancellationToken));
        await RunProcessingStageAsync(
            TripStage,
            () => trips.ApplyTelemetryAsync(telemetryRecord, driverAssignment?.DriverId, cancellationToken));
        await RunProcessingStageAsync(
            OverspeedAlertStage,
            () => overspeedAlerts.CreateAlertAsync(telemetryRecord, cancellationToken));
        await RunProcessingStageAsync(
            IdleAlertStage,
            () => idleAlerts.CreateAlertAsync(telemetryRecord, latestVehicleState, cancellationToken));
        var createdGeofenceEvents = await RunProcessingStageAsync(
            GeofenceStage,
            () => geofences.ApplyTelemetryAsync(telemetryRecord, cancellationToken));
        await RunProcessingStageAsync(
            GeofenceAlertStage,
            () => geofenceAlerts.CreateAlertsAsync(createdGeofenceEvents, cancellationToken));
        await RunProcessingStageAsync(
            GeofencePublishStage,
            () => geofenceEvents.PublishGeofenceEventsAsync(createdGeofenceEvents, cancellationToken));
        await RunProcessingStageAsync(
            LiveTrackingPublishStage,
            () => liveTrackingUpdates.PublishVehicleStateUpdatedAsync(latestVehicleState, cancellationToken));

        return TelemetryIngestionResult.Accepted();
    }

    private async Task RunProcessingStageAsync(string stage, Func<Task> action)
    {
        try
        {
            await action();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            RecordProcessingFailure(stage, exception);
            throw;
        }
    }

    private async Task<T> RunProcessingStageAsync<T>(string stage, Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            RecordProcessingFailure(stage, exception);
            throw;
        }
    }

    private void RecordProcessingFailure(string stage, Exception exception)
    {
        metrics.RecordTelemetryProcessingFailure(new TelemetryProcessingFailureSample(
            stage,
            exception.GetType().Name,
            exception.Message,
            DateTimeOffset.UtcNow));
    }

    private static string? ParseDeviceKey(string? authorizationHeader)
    {
        if (string.IsNullOrWhiteSpace(authorizationHeader))
        {
            return null;
        }

        const string prefix = "DeviceKey ";
        return authorizationHeader.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? authorizationHeader[prefix.Length..].Trim()
            : null;
    }
}
