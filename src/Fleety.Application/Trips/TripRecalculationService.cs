using Fleety.Application.Auditing;
using Fleety.Application.Common;
using Fleety.Application.Telemetry;
using Fleety.Domain.Identity;
using Fleety.Domain.Trips;

namespace Fleety.Application.Trips;

public sealed class TripRecalculationService(
    TripHistoryService tripHistory,
    ITripRepository trips,
    ITelemetryRecordRepository telemetryRecords,
    IAuditWriter? auditWriter = null,
    TripRecalculationOptions? options = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;
    private readonly TripRecalculationOptions options = options ?? new TripRecalculationOptions();

    public async Task<ApplicationResult<TripRecalculationResultDto>> RecalculateAsync(
        Guid tripId,
        CancellationToken cancellationToken = default)
    {
        var trip = await tripHistory.GetAsync(tripId, cancellationToken);
        if (!trip.IsSuccess)
        {
            return ApplicationResult<TripRecalculationResultDto>.Failure(trip.Error!);
        }

        var persistedTrip = await trips.GetByIdAsync(
            new OrganizationId(trip.Value.OrganizationId),
            new TripId(trip.Value.TripId),
            cancellationToken);
        if (persistedTrip is null)
        {
            return ApplicationResult<TripRecalculationResultDto>.Failure(ApplicationError.NotFound("Trip was not found."));
        }

        var requestedAt = DateTimeOffset.UtcNow;
        await auditWriter.RecordAsync(
            AuditActions.TripRecalculationRequested,
            AuditTargetTypes.Trip,
            tripId,
            AuditMetadata(trip.Value),
            cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        var telemetry = await telemetryRecords.ListByVehicleTimeRangeAsync(
            persistedTrip.OrganizationId,
            persistedTrip.VehicleId,
            persistedTrip.StartedAt,
            persistedTrip.EndedAt ?? persistedTrip.LastTelemetryAt,
            cancellationToken);
        if (telemetry.Count == 0)
        {
            return ApplicationResult<TripRecalculationResultDto>.Failure(
                ApplicationError.Validation("Trip cannot be recalculated because no telemetry exists in its time window."));
        }

        persistedTrip.RecalculateFromTelemetry(telemetry, options.MovementSpeedThresholdKph);
        await trips.SaveChangesAsync(cancellationToken);

        var recalculatedTrip = await tripHistory.GetAsync(tripId, cancellationToken);
        if (!recalculatedTrip.IsSuccess)
        {
            return ApplicationResult<TripRecalculationResultDto>.Failure(recalculatedTrip.Error!);
        }

        return ApplicationResult<TripRecalculationResultDto>.Success(new(
            recalculatedTrip.Value.TripId,
            recalculatedTrip.Value,
            requestedAt));
    }

    private static IReadOnlyDictionary<string, object?> AuditMetadata(TripDetailDto trip) =>
        new Dictionary<string, object?>
        {
            ["vehicleId"] = trip.Vehicle.Id,
            ["vehicleGroupId"] = trip.Vehicle.VehicleGroupId,
            ["status"] = trip.Status,
            ["startedAt"] = trip.StartedAt,
            ["endedAt"] = trip.EndedAt,
            ["routePointCount"] = trip.RoutePointCount
        };
}
