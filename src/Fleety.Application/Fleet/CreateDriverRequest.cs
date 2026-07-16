namespace Fleety.Application.Fleet;

public sealed record CreateDriverRequest(
    string DisplayName,
    string? Email,
    string? PhoneNumber,
    string? LicenseNumber,
    DateOnly? LicenseExpiresOn);
