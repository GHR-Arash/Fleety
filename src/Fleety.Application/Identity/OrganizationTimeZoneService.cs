using Fleety.Application.Authorization;

namespace Fleety.Application.Identity;

public sealed class OrganizationTimeZoneService(
    ICurrentOrganizationContext currentOrganization,
    IOrganizationSettingsRepository organizations)
{
    /// <summary>
    /// Resolves the current organization's configured timezone, falling back to UTC for legacy invalid values.
    /// </summary>
    public async Task<TimeZoneInfo> GetCurrentTimeZoneAsync(CancellationToken cancellationToken = default)
    {
        var settings = await organizations.GetAsync(currentOrganization.OrganizationId, cancellationToken);
        return ResolveOrUtc(settings?.DefaultTimezone);
    }

    public static TimeZoneInfo ResolveOrUtc(string? timezoneId)
    {
        if (string.IsNullOrWhiteSpace(timezoneId))
        {
            return TimeZoneInfo.Utc;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timezoneId.Trim());
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.Utc;
        }
        catch (InvalidTimeZoneException)
        {
            return TimeZoneInfo.Utc;
        }
    }

    public static bool IsValidTimezone(string timezoneId)
    {
        if (string.IsNullOrWhiteSpace(timezoneId))
        {
            return false;
        }

        try
        {
            _ = TimeZoneInfo.FindSystemTimeZoneById(timezoneId.Trim());
            return true;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
        catch (InvalidTimeZoneException)
        {
            return false;
        }
    }
}
