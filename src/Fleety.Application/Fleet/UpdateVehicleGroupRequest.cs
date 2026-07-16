namespace Fleety.Application.Fleet;

public sealed record UpdateVehicleGroupRequest(Guid VehicleGroupId, string Name, string? Description);
