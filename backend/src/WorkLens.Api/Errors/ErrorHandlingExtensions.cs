using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using WorkLens.Shared;

namespace WorkLens.Api.Errors;

/// <summary>DI and middleware registration for WorkLens ProblemDetails error handling.</summary>
public static class ErrorHandlingExtensions
{
    public static IServiceCollection AddWorkLensErrorHandling(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<ErrorOptions>(configuration.GetSection(ErrorOptions.SectionName));
        services.AddSingleton<ProblemDetailsWriter>();
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddProblemDetails(options => options.CustomizeProblemDetails = CustomizeProblemDetails);
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = HandleInvalidModelState;
        });

        return services;
    }

    private static void CustomizeProblemDetails(ProblemDetailsContext context)
    {
        var httpContext = context.HttpContext;
        var entry = ResolveStatusEntry(context.ProblemDetails.Status ?? httpContext.Response.StatusCode);
        var writer = httpContext.RequestServices.GetRequiredService<ProblemDetailsWriter>();

        writer.Populate(context.ProblemDetails, httpContext, new ProblemDescriptor(entry, entry.Detail));
    }

    public static WebApplication UseWorkLensErrorHandling(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages(HandleStatusCodeAsync);
        return app;
    }

    private static async Task HandleStatusCodeAsync(StatusCodeContext statusCodeContext)
    {
        var httpContext = statusCodeContext.HttpContext;
        var writer = httpContext.RequestServices.GetRequiredService<ProblemDetailsWriter>();
        var entry = ResolveStatusEntry(httpContext.Response.StatusCode);

        await writer.WriteAsync(httpContext, new ProblemDescriptor(entry, entry.Detail), httpContext.RequestAborted);
    }

    private static ErrorCatalogEntry ResolveStatusEntry(int statusCode)
    {
        var code = statusCode switch
        {
            StatusCodes.Status400BadRequest => ErrorCodes.MalformedRequest,
            StatusCodes.Status401Unauthorized => ErrorCodes.Unauthorized,
            StatusCodes.Status403Forbidden => ErrorCodes.Forbidden,
            StatusCodes.Status404NotFound => ErrorCodes.RouteNotFound,
            StatusCodes.Status415UnsupportedMediaType => ErrorCodes.UnsupportedMediaType,
            StatusCodes.Status428PreconditionRequired => ErrorCodes.PreconditionRequired,
            _ => ErrorCodes.InternalError,
        };

        return ErrorCatalog.Resolve(code);
    }

    private static ProblemDetailsActionResult HandleInvalidModelState(ActionContext actionContext)
    {
        var entry = ErrorCatalog.Resolve(ErrorCodes.MalformedRequest);
        var writer = actionContext.HttpContext.RequestServices.GetRequiredService<ProblemDetailsWriter>();
        return new ProblemDetailsActionResult(writer, new ProblemDescriptor(entry, entry.Detail));
    }

    private sealed class ProblemDetailsActionResult(ProblemDetailsWriter writer, ProblemDescriptor descriptor) : IActionResult
    {
        public Task ExecuteResultAsync(ActionContext context)
        {
            return writer.WriteAsync(context.HttpContext, descriptor, context.HttpContext.RequestAborted);
        }
    }
}
