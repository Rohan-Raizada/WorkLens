using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WorkLens.Api.Errors;
using WorkLens.Shared;

namespace WorkLens.Api.Tests;

public class ProblemDetailsTests : IClassFixture<ErrorTestApplicationFactory>
{
    private const string BaseRoute = "/_test/errors";
    private readonly ErrorTestApplicationFactory _factory;

    public ProblemDetailsTests(ErrorTestApplicationFactory factory)
    {
        _factory = factory;
        _factory.Logs.Clear();
    }

    /// <summary>PLT-S11 (Platform — Error Handling): DomainException maps to the catalog HTTP status, errorCode, traceId, and problem+json.</summary>
    [Fact]
    [Trait("Scenario", "PLT-S11")]
    public async Task DomainException_ReturnsMappedStatusErrorCodeTraceIdAndProblemJson()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri($"{BaseRoute}/not-found", UriKind.Relative));
        using var body = await ReadJsonAsync(response);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemDetailsWriter.ContentType);
        body.RootElement.GetProperty("errorCode").GetString().ShouldBe(ErrorCodes.ResourceNotFound);
        body.RootElement.GetProperty("status").GetInt32().ShouldBe(404);
        body.RootElement.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    /// <summary>PLT-S12 (Platform — Error Handling): Unhandled exceptions in Production return a generic 500 without leaking stack traces or SQL.</summary>
    [Fact]
    [Trait("Scenario", "PLT-S12")]
    public async Task UnhandledException_InProduction_ReturnsGeneric500WithoutInternals()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri($"{BaseRoute}/crash", UriKind.Relative));
        var rawBody = await response.Content.ReadAsStringAsync();
        using var body = JsonDocument.Parse(rawBody);

        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemDetailsWriter.ContentType);
        body.RootElement.GetProperty("errorCode").GetString().ShouldBe(ErrorCodes.InternalError);
        body.RootElement.GetProperty("detail").GetString().ShouldBe("An unexpected error occurred.");
        rawBody.ShouldNotContain("SELECT * FROM SecretTable");
        rawBody.ShouldNotContain("StackTrace");
    }

    /// <summary>PLT-S13 (Platform — Error Handling): Invalid input returns 422 with camelCase field paths including nested array indexes.</summary>
    [Fact]
    [Trait("Scenario", "PLT-S13")]
    public async Task InvalidInput_Returns422WithCamelCaseAndNestedArrayErrorKeys()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri($"{BaseRoute}/validation", UriKind.Relative));
        using var body = await ReadJsonAsync(response);

        response.StatusCode.ShouldBe(HttpStatusCode.UnprocessableEntity);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemDetailsWriter.ContentType);
        var errors = body.RootElement.GetProperty("errors");
        errors.GetProperty("items[2].minutes")[0].GetProperty("code").GetString().ShouldBe("OUT_OF_RANGE");
    }

    /// <summary>PLT-S14 (Platform — Error Handling): Stale row versions return 409 CONCURRENCY_CONFLICT including currentVersion.</summary>
    [Fact]
    [Trait("Scenario", "PLT-S14")]
    public async Task StaleRowVersion_Returns409ConcurrencyConflictWithCurrentVersion()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri($"{BaseRoute}/concurrency", UriKind.Relative));
        using var body = await ReadJsonAsync(response);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemDetailsWriter.ContentType);
        body.RootElement.GetProperty("errorCode").GetString().ShouldBe(ErrorCodes.ConcurrencyConflict);
        body.RootElement.GetProperty("currentVersion").GetString().ShouldBe("AAAAAAAB1Zk=");
    }

    /// <summary>PLT-S15 (Platform — Error Handling): Malformed JSON returns 400 MALFORMED_REQUEST and unsupported content types return 415.</summary>
    [Fact]
    [Trait("Scenario", "PLT-S15")]
    public async Task MalformedJson_Returns400AndWrongContentType_Returns415()
    {
        using var client = _factory.CreateClient();
        using var malformed = new StringContent("{ invalid json", Encoding.UTF8, "application/json");
        using var wrongType = new StringContent("plain text", Encoding.UTF8, "text/plain");

        using var badJsonResponse = await client.PostAsync(new Uri($"{BaseRoute}/echo", UriKind.Relative), malformed);
        using var badJsonBody = await ReadJsonAsync(badJsonResponse);
        using var mediaResponse = await client.PostAsync(new Uri($"{BaseRoute}/echo", UriKind.Relative), wrongType);
        using var mediaBody = await ReadJsonAsync(mediaResponse);

        badJsonResponse.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        badJsonBody.RootElement.GetProperty("errorCode").GetString().ShouldBe(ErrorCodes.MalformedRequest);
        mediaResponse.StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
        mediaBody.RootElement.GetProperty("errorCode").GetString().ShouldBe(ErrorCodes.UnsupportedMediaType);
    }

    /// <summary>PLT-S16 (Platform — Error Handling): Unknown routes return 404 ROUTE_NOT_FOUND in the standard problem+json shape.</summary>
    [Fact]
    [Trait("Scenario", "PLT-S16")]
    public async Task UnknownRoute_Returns404RouteNotFoundInProblemJsonShape()
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/does-not-exist", UriKind.Relative));
        using var body = await ReadJsonAsync(response);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe(ProblemDetailsWriter.ContentType);
        body.RootElement.GetProperty("errorCode").GetString().ShouldBe(ErrorCodes.RouteNotFound);
        body.RootElement.GetProperty("traceId").GetString().ShouldNotBeNullOrWhiteSpace();
    }

    /// <summary>PLT-S18 (Platform — Error Handling): Error traceId matches the X-Correlation-Id header and the logged entry.</summary>
    [Fact]
    [Trait("Scenario", "PLT-S18")]
    public async Task ErrorTraceId_MatchesCorrelationIdHeaderAndLogEntry()
    {
        const string correlationId = "req-test-12345678";
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"{BaseRoute}/crash", UriKind.Relative));
        request.Headers.Add(CorrelationIdConstants.HeaderName, correlationId);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(ProblemDetailsWriter.ContentType));

        using var response = await client.SendAsync(request);
        using var body = await ReadJsonAsync(response);

        var headerValue = response.Headers.GetValues(CorrelationIdConstants.HeaderName).Single();
        var traceId = body.RootElement.GetProperty("traceId").GetString();

        headerValue.ShouldBe(correlationId);
        traceId.ShouldBe(correlationId);
        _factory.Logs.ShouldContain(entry => entry.Contains(correlationId, StringComparison.Ordinal));
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        return JsonDocument.Parse(content);
    }
}
