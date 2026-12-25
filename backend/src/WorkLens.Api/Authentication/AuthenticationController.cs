using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WorkLens.Api.Errors;
using WorkLens.Api.RateLimiting;
using WorkLens.Application.Authentication;
using WorkLens.Application.Settings;
using WorkLens.Domain.Common;
using WorkLens.Shared;

namespace WorkLens.Api.Authentication;

/// <summary>Handles login, rotating refresh-token cookies, idempotent logout, and current-user profile reads.</summary>
[ApiController]
[Route("api/v1/auth")]
public sealed class AuthenticationController(
    IAuthenticationService authenticationService,
    IPasswordChangeService passwordChangeService,
    ICurrentUserContext currentUserContext,
    ProblemDetailsWriter problemDetailsWriter) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Login)]
    public async Task<IActionResult> LoginAsync([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var outcome = await authenticationService.LoginAsync(request, cancellationToken);
        if (outcome.IsFailure)
        {
            return ToProblemResult(outcome.Error);
        }

        AppendRefreshCookie(outcome.Value.RefreshToken, outcome.Value.RefreshExpiresUtc);
        return Ok(outcome.Value.Payload);
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<IActionResult> RefreshAsync(
        [FromHeader(Name = AuthConstants.ClientHeaderName)] string? clientHeader,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(clientHeader, AuthConstants.ExpectedClientHeaderValue, StringComparison.Ordinal))
        {
            var entry = ErrorCatalog.Resolve(ErrorCodes.AuthClientHeaderMissing);
            return ToProblemResult(new Error(entry.Code, entry.MessageKey));
        }

        Request.Cookies.TryGetValue(AuthConstants.RefreshCookieName, out var rawRefreshToken);
        var outcome = await authenticationService.RefreshAsync(rawRefreshToken, cancellationToken);
        if (outcome.IsFailure)
        {
            // After a lost race the cookie already holds the winner's new token.
            if (!string.Equals(outcome.Error.Code, ErrorCodes.AuthRefreshRace, StringComparison.Ordinal))
            {
                ClearRefreshCookie();
            }

            return ToProblemResult(outcome.Error);
        }

        AppendRefreshCookie(outcome.Value.RefreshToken, outcome.Value.RefreshExpiresUtc);
        return Ok(outcome.Value.Payload);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> LogoutAsync(CancellationToken cancellationToken)
    {
        Request.Cookies.TryGetValue(AuthConstants.RefreshCookieName, out var rawRefreshToken);
        await authenticationService.LogoutAsync(rawRefreshToken, cancellationToken);
        ClearRefreshCookie();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize(Policy = AuthConstants.AuthenticatedPolicyName)]
    public async Task<IActionResult> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        if (!currentUserContext.UserId.HasValue)
        {
            var entry = ErrorCatalog.Resolve(ErrorCodes.Unauthorized);
            return ToProblemResult(new Error(entry.Code, entry.MessageKey));
        }

        var outcome = await authenticationService.GetCurrentUserAsync(currentUserContext.UserId.Value, cancellationToken);
        return outcome.IsFailure ? ToProblemResult(outcome.Error) : Ok(outcome.Value);
    }

    [HttpGet("password-policy")]
    [Authorize(Policy = AuthConstants.AuthenticatedPolicyName)]
    public async Task<IActionResult> GetPasswordPolicyAsync(
        [FromServices] ISettingsService settings,
        CancellationToken cancellationToken)
    {
        var rules = PasswordRules.From(await settings.ValuesAsync(cancellationToken));
        return Ok(new { rules.MinLength, PasswordPolicy.MaxLength });
    }

    [HttpPost("change-password")]
    [Authorize(Policy = AuthConstants.AuthenticatedPolicyName)]
    [EnableRateLimiting(RateLimitPolicies.PasswordChange)]
    public async Task<IActionResult> ChangePasswordAsync(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (!currentUserContext.UserId.HasValue)
        {
            var entry = ErrorCatalog.Resolve(ErrorCodes.Unauthorized);
            return ToProblemResult(new Error(entry.Code, entry.MessageKey));
        }

        var outcome = await passwordChangeService.ChangeAsync(currentUserContext.UserId.Value, request, cancellationToken);
        if (outcome.IsFailure)
        {
            return ToProblemResult(outcome.Error);
        }

        AppendRefreshCookie(outcome.Value.RefreshToken, outcome.Value.RefreshExpiresUtc);
        return Ok(outcome.Value.Payload);
    }

    private void AppendRefreshCookie(string rawRefreshToken, DateTime expiresUtc)
    {
        Response.Cookies.Append(AuthConstants.RefreshCookieName, rawRefreshToken, BuildCookieOptions(expiresUtc));
    }

    private void ClearRefreshCookie()
    {
        Response.Cookies.Delete(AuthConstants.RefreshCookieName, BuildCookieOptions(expiresUtc: null));
    }

    private static CookieOptions BuildCookieOptions(DateTime? expiresUtc) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = AuthConstants.RefreshCookiePath,
        Expires = expiresUtc.HasValue ? new DateTimeOffset(expiresUtc.Value, TimeSpan.Zero) : null,
    };

    private ProblemResult ToProblemResult(Error error)
    {
        var entry = ErrorCatalog.Resolve(error.Code);
        return new ProblemResult(problemDetailsWriter, new ProblemDescriptor(entry, entry.Detail));
    }

    private sealed class ProblemResult(ProblemDetailsWriter writer, ProblemDescriptor descriptor) : IActionResult
    {
        public Task ExecuteResultAsync(ActionContext context)
        {
            return writer.WriteAsync(context.HttpContext, descriptor, context.HttpContext.RequestAborted);
        }
    }
}
