namespace Fleety.Application.Fleet;

public sealed record UpdateDriverRequest(
    Guid DriverId,
    string DisplayName,
    string? Email,
    string? PhoneNumber,
    string? LicenseNumber,
    DateOnly? LicenseExpiresOn);
