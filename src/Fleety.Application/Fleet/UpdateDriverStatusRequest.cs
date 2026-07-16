namespace Fleety.Application.Fleet;

public sealed record UpdateDriverStatusRequest(Guid DriverId, string Status);
