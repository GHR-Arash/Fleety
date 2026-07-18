using System.Globalization;

namespace Fleety.Application.Reports;

public static class OrganizationReportTime
{
    /// <summary>
    /// Converts an organization-local date to the first instant of that day.
    /// </summary>
    public static DateTimeOffset StartOfDay(DateOnly date, TimeZoneInfo timeZone)
    {
        var local = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, timeZone.GetUtcOffset(local));
    }

    /// <summary>
    /// Converts an organization-local date to the final tick of that day.
    /// </summary>
    public static DateTimeOffset EndOfDay(DateOnly date, TimeZoneInfo timeZone)
    {
        var local = date.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, timeZone.GetUtcOffset(local));
    }

    public static DateTimeOffset? StartOfDay(DateTime? date, TimeZoneInfo timeZone) =>
        date is null ? null : StartOfDay(DateOnly.FromDateTime(date.Value), timeZone);

    public static DateTimeOffset? EndOfDay(DateTime? date, TimeZoneInfo timeZone) =>
        date is null ? null : EndOfDay(DateOnly.FromDateTime(date.Value), timeZone);

    public static string FormatTimestamp(DateTimeOffset timestamp, TimeZoneInfo timeZone) =>
        TimeZoneInfo.ConvertTime(timestamp, timeZone).ToString("O", CultureInfo.InvariantCulture);
}
