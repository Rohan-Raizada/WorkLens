using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using WorkLens.Api.Authentication;
using WorkLens.Api.Errors;
using WorkLens.Shared;

namespace WorkLens.Api.Tests;

public class AuthenticationEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    /// <summary>
    /// AUTH-S24 (Authentication — Logout): Calling logout with no refresh cookie succeeds with 204
    /// and emits a Set-Cookie header clearing wl_rt (idempotent).
    /// </summary>
    [Fact]
    [Trait("Scenario", "AUTH-S24")]
    public async Task Logout_GivenNoCookie_ReturnsNoContentAndClearsRefreshCookie()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(new Uri("/api/v1/auth/logout", UriKind.Relative), content: null);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        response.Headers.TryGetValues("Set-Cookie", out var setCookies).ShouldBeTrue();
        setCookies.ShouldContain(cookie => cookie.StartsWith($"{AuthConstants.RefreshCookieName}=", StringComparison.Ordinal));
    }

    /// <summary>
    /// AUTH-S29 (Authentication — Refresh): Calling /api/v1/auth/refresh without the X-WL-Client header
    /// is rejected with 400 AUTH_CLIENT_HEADER_MISSING.
    /// </summary>
    [Fact]
    [Trait("Scenario", "AUTH-S29")]
    public async Task Refresh_GivenMissingClientHeader_ReturnsBadRequestWithErrorCode()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(new Uri("/api/v1/auth/refresh", UriKind.Relative), content: null);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemDetailsWriter.ContentType);
        body.RootElement.GetProperty("errorCode").GetString().ShouldBe(ErrorCodes.AuthClientHeaderMissing);
    }

    [Fact]
    public async Task GetCurrentUser_GivenNoAccessToken_ReturnsUnauthorizedProblemJson()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/auth/me", UriKind.Relative));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        body.RootElement.GetProperty("errorCode").GetString().ShouldBe(ErrorCodes.Unauthorized);
    }
}
