using Fleety.Domain.Identity;

namespace Fleety.Domain.Organizations;

public sealed class Organization
{
    private Organization()
    {
    }

    public Organization(OrganizationId id, string name, string defaultTimezone)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultTimezone);

        Id = id;
        Name = name;
        DefaultTimezone = defaultTimezone;
        Status = OrganizationStatuses.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public OrganizationId Id { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string DefaultTimezone { get; private set; } = string.Empty;

    public string Status { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public void UpdateDetails(string name, string defaultTimezone, DateTimeOffset updatedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(defaultTimezone);

        if (updatedAt == default)
        {
            throw new ArgumentException("Organization update timestamp is required.", nameof(updatedAt));
        }

        Name = name.Trim();
        DefaultTimezone = defaultTimezone.Trim();
        UpdatedAt = updatedAt;
    }
}
