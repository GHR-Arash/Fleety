namespace Fleety.Application.Fleet;

public sealed record CreateDriverAssignmentRequest(Guid VehicleId, Guid DriverId);
