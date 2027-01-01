using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WorkLens.Api.RateLimiting;
using WorkLens.Application.Authentication;

namespace WorkLens.Api.Authentication;

/// <summary>The two anonymous steps of a forgotten password.</summary>
[ApiController]
[Route("api/v1/auth")]
[AllowAnonymous]
[EnableRateLimiting(RateLimitPolicies.Login)]
public sealed class PasswordResetController(IPasswordResetService resets) : ControllerBase
{
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotAsync([FromBody] ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await resets.RequestAsync(request, cancellationToken);
        return NoContent();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetAsync([FromBody] ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await resets.ResetAsync(request, cancellationToken);
        return NoContent();
    }
}
