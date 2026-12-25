using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using WorkLens.Api.Errors;
using WorkLens.Shared;

namespace WorkLens.Api.Authentication;

/// <summary>
/// Answers with a specific code when a permission check failed because of the session itself, so the
/// client can refresh a stale token or send the user to change a temporary password.
/// </summary>
public sealed class SessionProblemResultHandler(ProblemDetailsWriter writer) : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _fallback = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        var reason = authorizeResult.AuthorizationFailure?.FailureReasons.FirstOrDefault();
        if (reason is null)
        {
            await _fallback.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        var entry = ErrorCatalog.Resolve(reason.Message);
        await writer.WriteAsync(context, new ProblemDescriptor(entry, entry.Detail), context.RequestAborted);
    }
}
