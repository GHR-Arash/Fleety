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
        Assert.Contains("FLEETY_PROBE_VEHICLE_COUNT", script);
        Assert.Contains("readPositiveIntegerOption('vehicles'", script);
        Assert.Contains("FLEETY_PROBE_SAMPLES_PER_VEHICLE", script);
        Assert.Contains("readPositiveIntegerOption('samples-per-vehicle'", script);
        Assert.Contains("FLEETY_PROBE_CONCURRENCY", script);
        Assert.Contains("readPositiveIntegerOption('timeout-ms'", script);
        Assert.Contains("FLEETY_PROBE_OUTPUT_EVENT_LIMIT", script);
        Assert.Contains("readNonNegativeIntegerOption", script);
        Assert.Contains("'output-event-limit'", script);
        Assert.Contains("limitDiagnostics", script);
        Assert.Contains("missedVehicleIdOutputLimit", script);
        Assert.Contains("FLEETY_PROBE_BROWSER_EXECUTABLE_PATH", script);
        Assert.Contains("readStringOption", script);
        Assert.Contains("'browser-executable-path'", script);
        Assert.Contains("latencySummary", script);
        Assert.Contains("missedBrowserUpdateCount", script);
        Assert.Contains("publishToBrowserMilliseconds", script);
    }

    [Fact]
    public async Task PackageManifest_WiresProbeScriptsAndPlaywrightDependency()
    {
        var manifest = await File.ReadAllTextAsync(FindRepoFile("package.json"));
        var lockfile = await File.ReadAllTextAsync(FindRepoFile("package-lock.json"));

        Assert.Contains("\"probe:live-latency\": \"node scripts/live-latency-probe.mjs\"", manifest);
        Assert.Contains("\"probe:live-latency:mvp-load\": \"node scripts/live-latency-probe.mjs --vehicles=1000 --samples-per-vehicle=1 --concurrency=25 --timeout-ms=300000 --output-event-limit=0\"", manifest);
        Assert.Contains("\"probe:live-latency:check\": \"node --check scripts/live-latency-probe.mjs\"", manifest);
        Assert.Contains("\"playwright:install\": \"playwright install chromium\"", manifest);
        Assert.Contains("\"playwright\": \"1.61.1\"", manifest);
        Assert.Contains("\"lockfileVersion\": 3", lockfile);
        Assert.Contains("\"playwright\": \"1.61.1\"", lockfile);
    }

    private static string FindProbeScript()
    {
        return FindRepoFile(Path.Combine("scripts", "live-latency-probe.mjs"));
    }

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"Could not find {relativePath} from test output.");
    }
}
