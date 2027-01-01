using System.Diagnostics;
using System.Text.RegularExpressions;

namespace WorkLens.Api.Errors;

/// <summary>Propagates a validated correlation ID header and aligns it with the request trace identifier.</summary>
public sealed partial class CorrelationIdMiddleware(RequestDelegate next)
{
    private const int MinLength = 8;
    private const int MaxLength = 64;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context.Request.Headers);

        context.Items[CorrelationIdConstants.ItemKey] = correlationId;
        context.TraceIdentifier = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CorrelationIdConstants.HeaderName] = correlationId;
            return Task.CompletedTask;
        });

        await next(context);
    }

    public static string GetCurrent(HttpContext context)
    {
        return context.Items.TryGetValue(CorrelationIdConstants.ItemKey, out var value) && value is string id
            ? id
            : context.TraceIdentifier;
    }

    private static string ResolveCorrelationId(IHeaderDictionary headers)
    {
        if (headers.TryGetValue(CorrelationIdConstants.HeaderName, out var values))
        {
            var candidate = values.ToString();
            if (IsValid(candidate))
            {
                return candidate;
            }
        }

        var activityTraceId = Activity.Current?.TraceId.ToString();
        return !string.IsNullOrWhiteSpace(activityTraceId)
            ? activityTraceId
            : Guid.CreateVersion7().ToString("N");
    }

    private static bool IsValid(string value)
    {
        return value.Length is >= MinLength and <= MaxLength && ValidPattern().IsMatch(value);
    }

    [GeneratedRegex("^[A-Za-z0-9-]+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 100)]
    private static partial Regex ValidPattern();
}
