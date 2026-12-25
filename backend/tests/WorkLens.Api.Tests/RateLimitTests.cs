using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using WorkLens.Application.Authentication;
using WorkLens.Shared;

namespace WorkLens.Api.Tests;

public class RateLimitTests
{
    private const string AddressHeader = "X-Test-Remote-Address";
    private const int AllowedPerMinute = 10;

    /// <summary>AUTH-S12: the eleventh login request from one address within a minute is refused.</summary>
    [Fact]
    [Trait("Scenario", "AUTH-S12")]
    public async Task Login_EleventhRequestInAMinute_IsRefusedWithRetryAfter()
    {
        await using var factory = new AddressedFactory();
        using var client = factory.CreateClient();
        for (var attempt = 0; attempt < AllowedPerMinute; attempt++)
        {
            using var allowed = await LoginFromAsync(client, "10.0.0.1");
            allowed.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
        }

        using var refused = await LoginFromAsync(client, "10.0.0.1");

        refused.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        refused.Headers.RetryAfter!.Delta.ShouldBe(TimeSpan.FromSeconds(60));
        using var problem = JsonDocument.Parse(await refused.Content.ReadAsStringAsync());
        problem.RootElement.GetProperty("errorCode").GetString().ShouldBe(ErrorCodes.AuthRateLimited);
    }

    /// <summary>AUTH-S70: one address using up its attempts does not affect another.</summary>
    [Fact]
    [Trait("Scenario", "AUTH-S70")]
    public async Task Login_FromAnotherAddress_IsUnaffected()
    {
        await using var factory = new AddressedFactory();
        using var client = factory.CreateClient();
        for (var attempt = 0; attempt <= AllowedPerMinute; attempt++)
        {
            using var used = await LoginFromAsync(client, "10.0.0.1");
        }

        using var other = await LoginFromAsync(client, "10.0.0.2");

        other.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
    }

    /// <summary>Sends input that is rejected before any database lookup, so only the limit is under test.</summary>
    private static async Task<HttpResponseMessage> LoginFromAsync(HttpClient client, string address)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri("/api/v1/auth/login", UriKind.Relative))
        {
            Content = JsonContent.Create(new LoginRequest("not-an-email", "x")),
        };
        request.Headers.Add(AddressHeader, address);
        return await client.SendAsync(request);
    }

    /// <summary>The test server has no network address, so this takes one from a header.</summary>
    private sealed class AddressedFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) =>
            builder.ConfigureServices(services => services.AddSingleton<IStartupFilter, AddressFilter>());
    }

    private sealed class AddressFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                if (context.Request.Headers.TryGetValue(AddressHeader, out var address))
                {
                    context.Connection.RemoteIpAddress = IPAddress.Parse(address.ToString());
                }

                return following(context);
            });
            next(app);
        };
    }
}
