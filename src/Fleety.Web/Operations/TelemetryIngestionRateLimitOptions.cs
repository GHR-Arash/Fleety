namespace Fleety.Web.Operations;

public sealed class TelemetryIngestionRateLimitOptions
{
    public const string SectionName = "TelemetryIngestionRateLimit";

    public bool Enabled { get; set; } = true;

    public int PermitLimit { get; set; } = 120;

    public int WindowSeconds { get; set; } = 60;

    public void Normalize()
    {
        if (PermitLimit < 1)
        {
            PermitLimit = 1;
        }

        if (WindowSeconds < 1)
        {
            WindowSeconds = 1;
        }
    }
}
