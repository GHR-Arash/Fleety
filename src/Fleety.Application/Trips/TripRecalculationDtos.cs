namespace Fleety.Application.Trips;

public sealed record TripRecalculationResultDto(
    Guid TripId,
    TripDetailDto Trip,
    DateTimeOffset RequestedAt);
