using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using WorkLens.Shared;

namespace WorkLens.Api.Errors;

/// <summary>Writes RFC 9457 ProblemDetails payloads with stable WorkLens extension fields.</summary>
public sealed class ProblemDetailsWriter(IOptions<ErrorOptions> options)
{
    public const string ContentType = "application/problem+json";
    private const string ErrorCodeField = "errorCode";
    private const string TraceIdField = "traceId";
    private const string ErrorsField = "errors";
    private const string CurrentVersionField = "currentVersion";
    private const string CurrentField = "current";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public async Task WriteAsync(HttpContext context, ProblemDescriptor descriptor, CancellationToken cancellationToken)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        var problem = BuildProblemDetails(context, descriptor);

        context.Response.StatusCode = descriptor.Entry.HttpStatus;
        context.Response.ContentType = ContentType;
        context.Response.Headers[CorrelationIdConstants.HeaderName] = CorrelationIdMiddleware.GetCurrent(context);

        await JsonSerializer.SerializeAsync(context.Response.Body, problem, SerializerOptions, cancellationToken);
    }

    public void Populate(ProblemDetails problem, HttpContext context, ProblemDescriptor descriptor)
    {
        var baseUri = options.Value.TypeBaseUri.TrimEnd('/');
        problem.Type = $"{baseUri}/{descriptor.Entry.TypeSlug}";
        problem.Title = descriptor.Entry.Title;
        problem.Status = descriptor.Entry.HttpStatus;
        problem.Detail = descriptor.Detail;
        problem.Instance = context.Request.Path.Value;
        problem.Extensions[ErrorCodeField] = descriptor.Entry.Code;
        problem.Extensions[TraceIdField] = CorrelationIdMiddleware.GetCurrent(context);
        AddOptionalExtensions(problem, descriptor);
    }

    private ProblemDetails BuildProblemDetails(HttpContext context, ProblemDescriptor descriptor)
    {
        var problem = new ProblemDetails();
        Populate(problem, context, descriptor);
        return problem;
    }

    private static void AddOptionalExtensions(ProblemDetails problem, ProblemDescriptor descriptor)
    {
        if (descriptor.FieldErrors is { Count: > 0 })
        {
            problem.Extensions[ErrorsField] = descriptor.FieldErrors;
        }

        if (!string.IsNullOrWhiteSpace(descriptor.CurrentVersion))
        {
            problem.Extensions[CurrentVersionField] = descriptor.CurrentVersion;
        }

        if (descriptor.CurrentResource is not null)
        {
            problem.Extensions[CurrentField] = descriptor.CurrentResource;
        }
    }
}
