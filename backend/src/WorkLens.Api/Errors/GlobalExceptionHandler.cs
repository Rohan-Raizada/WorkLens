using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkLens.Shared;

namespace WorkLens.Api.Errors;

/// <summary>Global exception handler converting all unhandled failures into safe RFC 9457 ProblemDetails responses.</summary>
public sealed partial class GlobalExceptionHandler(
    ProblemDetailsWriter writer,
    IOptions<ErrorOptions> options,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var descriptor = MapException(exception);
        LogException(httpContext, descriptor, exception);

        await writer.WriteAsync(httpContext, descriptor, cancellationToken);
        return true;
    }

    private ProblemDescriptor MapException(Exception exception)
    {
        return exception switch
        {
            DomainException domain => MapDomainException(domain),
            DbUpdateConcurrencyException => FromCode(ErrorCodes.ConcurrencyConflict),
            BadHttpRequestException badRequest => MapBadHttpRequest(badRequest),
            JsonException => FromCode(ErrorCodes.MalformedRequest),
            UnauthorizedAccessException => FromCode(ErrorCodes.Forbidden),
            _ => MapUnexpected(exception),
        };
    }

    private static ProblemDescriptor MapDomainException(DomainException exception)
    {
        var entry = ErrorCatalog.Resolve(exception.ErrorCode);
        return new ProblemDescriptor(entry, exception.Detail)
        {
            FieldErrors = exception.FieldErrors,
            CurrentVersion = exception.CurrentVersion,
            CurrentResource = exception.CurrentResource,
        };
    }

    private static ProblemDescriptor MapBadHttpRequest(BadHttpRequestException exception)
    {
        var code = exception.StatusCode == StatusCodes.Status415UnsupportedMediaType
            ? ErrorCodes.UnsupportedMediaType
            : ErrorCodes.MalformedRequest;

        return FromCode(code);
    }

    private ProblemDescriptor MapUnexpected(Exception exception)
    {
        var entry = ErrorCatalog.Resolve(ErrorCodes.InternalError);
        var detail = options.Value.IncludeExceptionDetails ? exception.Message : entry.Detail;
        return new ProblemDescriptor(entry, detail);
    }

    private static ProblemDescriptor FromCode(string errorCode)
    {
        var entry = ErrorCatalog.Resolve(errorCode);
        return new ProblemDescriptor(entry, entry.Detail);
    }

    private void LogException(HttpContext context, ProblemDescriptor descriptor, Exception exception)
    {
        var traceId = CorrelationIdMiddleware.GetCurrent(context);
        if (descriptor.Entry.HttpStatus >= StatusCodes.Status500InternalServerError)
        {
            LogServerError(logger, exception, descriptor.Entry.Code, traceId);
            return;
        }

        LogClientError(logger, descriptor.Entry.Code, descriptor.Entry.HttpStatus, traceId);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception mapped to {ErrorCode} (traceId={TraceId})")]
    private static partial void LogServerError(ILogger logger, Exception exception, string errorCode, string traceId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Request failed with {ErrorCode} (status={StatusCode}, traceId={TraceId})")]
    private static partial void LogClientError(ILogger logger, string errorCode, int statusCode, string traceId);
}
