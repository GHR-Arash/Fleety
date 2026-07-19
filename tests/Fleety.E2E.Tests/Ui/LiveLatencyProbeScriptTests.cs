namespace Fleety.E2E.Tests.Ui;

public sealed class LiveLatencyProbeScriptTests
{
    [Fact]
    public async Task Script_UsesBrowserDiagnosticsAndSeededTelemetry()
    {
        var script = await File.ReadAllTextAsync(FindProbeScript());

        Assert.Contains("chromium.launch", script);
        Assert.Contains("/dev/bootstrap", script);
        Assert.Contains("/dev/sign-in", script);
        Assert.Contains("/api/ingestion/http/telemetry", script);
        Assert.Contains("fleety:live-vehicle-state-updated", script);
        Assert.Contains("__fleetyLiveTrackingDiagnostics.snapshot", script);
        Assert.Contains("/api/operations/telemetry-latency", script);
    }

    private static string FindProbeScript()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "scripts", "live-latency-probe.mjs");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("Could not find scripts/live-latency-probe.mjs from test output.");
    }
}
