using Fleety.Domain.Identity;

namespace Fleety.Domain.Fleet;

public sealed class VehicleGroup
{
    public const int NameMaxLength = 120;
    public const int DescriptionMaxLength = 500;

    private VehicleGroup()
    {
    }

    public VehicleGroup(
        VehicleGroupId id,
        OrganizationId organizationId,
        string name,
        string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmedName = name.Trim();
        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        if (trimmedName.Length > NameMaxLength)
        {
            throw new ArgumentException(
                $"Vehicle group name cannot exceed {NameMaxLength} characters.",
                nameof(name));
        }

        if (trimmedDescription is { Length: > DescriptionMaxLength })
        {
            throw new ArgumentException(
                $"Vehicle group description cannot exceed {DescriptionMaxLength} characters.",
                nameof(description));
        }

        Id = id;
        OrganizationId = organizationId;
        Name = trimmedName;
        Description = trimmedDescription;
        Status = VehicleGroupStatuses.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public VehicleGroupId Id { get; private set; }

    public OrganizationId OrganizationId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public string Status { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void UpdateDetails(string name, string? description = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        var trimmedName = name.Trim();
        var trimmedDescription = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

        if (trimmedName.Length > NameMaxLength)
        {
            throw new ArgumentException(
                $"Vehicle group name cannot exceed {NameMaxLength} characters.",
                nameof(name));
        }

        if (trimmedDescription is { Length: > DescriptionMaxLength })
        {
            throw new ArgumentException(
                $"Vehicle group description cannot exceed {DescriptionMaxLength} characters.",
                nameof(description));
        }

        Name = trimmedName;
        Description = trimmedDescription;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
