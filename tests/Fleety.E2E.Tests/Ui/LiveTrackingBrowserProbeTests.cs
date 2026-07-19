using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Fleety.E2E.Tests.Ui;

public sealed class LiveTrackingBrowserProbeTests
{
    [Fact]
    public async Task LiveTrackingBrowserModule_ExposesProbeHooks()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();

        using var response = await client.GetAsync("/Components/Pages/LiveTracking.razor.js");
        var script = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("__fleetyLiveTrackingDiagnostics", script);
        Assert.Contains("fleety:live-vehicle-state-updated", script);
        Assert.Contains("recordVehicleUpdateReceived", script);
        Assert.Contains("publishToBrowserMilliseconds", script);
        Assert.Contains("browserApplyMilliseconds", script);
    }
}
