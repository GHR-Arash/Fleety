using Fleety.Application.Reports;

namespace Fleety.Application.Tests.Reports;

public sealed class OrganizationReportTimeTests
{
    [Fact]
    public void StartAndEndOfDay_UseOrganizationTimezoneOffset()
    {
        var timeZone = NonUtcTimeZone();
        var date = new DateOnly(2026, 7, 18);

        var from = OrganizationReportTime.StartOfDay(date, timeZone);
        var to = OrganizationReportTime.EndOfDay(date, timeZone);

        Assert.Equal(new DateTime(2026, 7, 18, 0, 0, 0), from.DateTime);
        Assert.Equal(TimeOnly.MaxValue, TimeOnly.FromDateTime(to.DateTime));
        Assert.Equal(timeZone.GetUtcOffset(from.DateTime), from.Offset);
        Assert.Equal(timeZone.GetUtcOffset(to.DateTime), to.Offset);
    }

    [Fact]
    public void FormatTimestamp_ConvertsToOrganizationTimezone()
    {
        var timeZone = NonUtcTimeZone();
        var timestamp = new DateTimeOffset(2026, 7, 18, 8, 30, 0, TimeSpan.Zero);

        var formatted = OrganizationReportTime.FormatTimestamp(timestamp, timeZone);
        var expected = TimeZoneInfo.ConvertTime(timestamp, timeZone).ToString("O", System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(expected, formatted);
        Assert.DoesNotContain("+00:00", formatted, StringComparison.Ordinal);
    }

    private static TimeZoneInfo NonUtcTimeZone()
    {
        foreach (var id in new[] { "Asia/Tehran", "Iran Standard Time", "India Standard Time" })
        {
            try
            {
                var timeZone = TimeZoneInfo.FindSystemTimeZoneById(id);
                if (timeZone.GetUtcOffset(new DateTime(2026, 7, 18)) != TimeSpan.Zero)
                {
                    return timeZone;
                }
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        throw new InvalidOperationException("No non-UTC timezone is available for the test host.");
    }
}
