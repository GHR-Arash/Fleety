using Microsoft.AspNetCore.Mvc.Testing;

namespace Fleety.E2E.Tests.Api;

public sealed class MeEndpointTests
{
    [Fact]
    public async Task MeEndpoint_RejectsUnauthenticatedRequests()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/api/me");

        Assert.False(response.IsSuccessStatusCode);
        Assert.True(
            response.StatusCode is System.Net.HttpStatusCode.Unauthorized
                or System.Net.HttpStatusCode.Redirect,
            $"Expected 401 or 302, got {(int)response.StatusCode}.");
    }
}
