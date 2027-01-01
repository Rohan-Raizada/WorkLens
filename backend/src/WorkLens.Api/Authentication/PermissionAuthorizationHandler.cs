using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using WorkLens.Application.Authentication;
using WorkLens.Shared;

namespace WorkLens.Api.Authentication;

/// <summary>
/// Evaluates <see cref="PermissionRequirement"/> against the employee's cached active status,
/// permission version, temporary-password restriction, and union of granted permissions.
/// </summary>
public sealed class PermissionAuthorizationHandler(IPermissionLookup permissionLookup)
    : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        var employeeId = ReadEmployeeId(context.User);
        if (!employeeId.HasValue)
        {
            return;
        }

        if (RequiresPasswordChange(context.User))
        {
            context.Fail(new AuthorizationFailureReason(this, ErrorCodes.AuthPasswordChangeRequired));
            return;
        }

        var snapshot = await permissionLookup.GetAccessSnapshotAsync(employeeId.Value);
        if (snapshot is null || !snapshot.IsActive)
        {
            return;
        }

        if (!MatchesPermissionVersion(context.User, snapshot.PermissionVersion))
        {
            context.Fail(new AuthorizationFailureReason(this, ErrorCodes.AuthTokenStale));
            return;
        }

        if (requirement.AllowedPermissions.Any(snapshot.Permissions.Contains))
        {
            context.Succeed(requirement);
        }
    }

    private static Guid? ReadEmployeeId(ClaimsPrincipal user)
    {
        var rawId = user.FindFirstValue(AuthConstants.SubjectClaim) ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(rawId, out var employeeId) ? employeeId : null;
    }

    private static bool RequiresPasswordChange(ClaimsPrincipal user)
    {
        var claimValue = user.FindFirstValue(AuthConstants.MustChangeCredentialsClaim);
        return string.Equals(claimValue, "true", StringComparison.OrdinalIgnoreCase);
    }

    private static bool MatchesPermissionVersion(ClaimsPrincipal user, int expectedVersion)
    {
        var rawVersion = user.FindFirstValue(AuthConstants.PermissionVersionClaim);
        return int.TryParse(rawVersion, NumberStyles.Integer, CultureInfo.InvariantCulture, out var claimVersion)
            && claimVersion == expectedVersion;
    }
}
