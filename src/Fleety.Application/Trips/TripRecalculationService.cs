using Fleety.Application.Auditing;
using Fleety.Application.Common;

namespace Fleety.Application.Trips;

public sealed class TripRecalculationService(
    TripHistoryService tripHistory,
    IAuditWriter? auditWriter = null)
{
    private readonly IAuditWriter auditWriter = auditWriter ?? NullAuditWriter.Instance;

    public async Task<ApplicationResult<TripRecalculationResultDto>> RecalculateAsync(
        Guid tripId,
        CancellationToken cancellationToken = default)
    {
        var trip = await tripHistory.GetAsync(tripId, cancellationToken);
        if (!trip.IsSuccess)
        {
            return ApplicationResult<TripRecalculationResultDto>.Failure(trip.Error!);
        }

        var requestedAt = DateTimeOffset.UtcNow;
        await auditWriter.RecordAsync(
            AuditActions.TripRecalculationRequested,
            AuditTargetTypes.Trip,
            tripId,
            AuditMetadata(trip.Value),
            cancellationToken);
        await auditWriter.SaveChangesAsync(cancellationToken);

        return ApplicationResult<TripRecalculationResultDto>.Success(new(
            trip.Value.TripId,
            trip.Value,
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
