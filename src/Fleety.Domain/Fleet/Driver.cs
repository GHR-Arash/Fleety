using Fleety.Domain.Identity;

namespace Fleety.Domain.Fleet;

public sealed class Driver
{
    public const int DisplayNameMaxLength = 200;
    public const int EmailMaxLength = 256;
    public const int PhoneNumberMaxLength = 40;
    public const int LicenseNumberMaxLength = 80;

    private Driver()
    {
    }

    public Driver(
        DriverId id,
        OrganizationId organizationId,
        string displayName,
        string? email = null,
        string? phoneNumber = null,
        string? licenseNumber = null,
        DateOnly? licenseExpiresOn = null)
    {
        Id = id;
        OrganizationId = organizationId;
        Status = DriverStatuses.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;

        UpdateProfile(displayName, email, phoneNumber, licenseNumber, licenseExpiresOn);

        UpdatedAt = CreatedAt;
    }

    public DriverId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public string DisplayName { get; private set; } = string.Empty;

    public string? Email { get; private set; }

    public string? PhoneNumber { get; private set; }

    public string? LicenseNumber { get; private set; }

    public DateOnly? LicenseExpiresOn { get; private set; }

    public string Status { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public DateTimeOffset? ArchivedAt { get; private set; }

    public bool IsArchived => Status == DriverStatuses.Archived;

    public void UpdateProfile(
        string displayName,
        string? email = null,
        string? phoneNumber = null,
        string? licenseNumber = null,
        DateOnly? licenseExpiresOn = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(displayName);
        EnsureNotArchived();

        DisplayName = TrimRequired(displayName, DisplayNameMaxLength, nameof(displayName));
        Email = TrimOptional(email, EmailMaxLength, nameof(email));
        PhoneNumber = TrimOptional(phoneNumber, PhoneNumberMaxLength, nameof(phoneNumber));
        LicenseNumber = TrimOptional(licenseNumber, LicenseNumberMaxLength, nameof(licenseNumber));
        LicenseExpiresOn = licenseExpiresOn;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Suspend()
    {
        EnsureNotArchived();
        Status = DriverStatuses.Suspended;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Activate()
    {
        EnsureNotArchived();
        Status = DriverStatuses.Active;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Archive()
    {
        if (IsArchived)
        {
            return;
        }

        Status = DriverStatuses.Archived;
        ArchivedAt = DateTimeOffset.UtcNow;
        UpdatedAt = ArchivedAt.Value;
    }

    private void EnsureNotArchived()
    {
        if (IsArchived)
        {
            throw new InvalidOperationException("Archived drivers cannot be changed.");
        }
    }

    private static string TrimRequired(string value, int maxLength, string parameterName)
    {
        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);
        }

        return trimmed;
    }

    private static string? TrimOptional(string? value, int maxLength, string parameterName)
    {
        var trimmed = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        if (trimmed is { Length: > 0 } && trimmed.Length > maxLength)
        {
            throw new ArgumentException(
                $"{parameterName} cannot exceed {maxLength} characters.",
                parameterName);
        }

        return trimmed;
    }
}
