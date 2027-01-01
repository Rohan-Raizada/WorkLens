using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using WorkLens.Api;

namespace WorkLens.Api.Tests;

public class HealthEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Live_ReturnsOk()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(ApiRoutes.HealthLive, UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    // Test-first example: scenarios from docs/features/platform-capabilities.md written before the feature exists.
    [Fact(Skip = "PENDING")]
    [Trait("Scenario", "PLT-S84")]
    public void Ready_WhenDatabaseIsUnreachable_Returns503WhileLiveStays200()
    {
        // Pending: arrange an unreachable database, then assert ready=503 and live=200 (implemented with PLT-11).
    }

    [Fact(Skip = "PENDING")]
    [Trait("Scenario", "PLT-S89")]
    public void Live_MakesNoDatabaseCall()
    {
        // Pending: assert the live check never touches the database connection (implemented with PLT-11).
    }
}
