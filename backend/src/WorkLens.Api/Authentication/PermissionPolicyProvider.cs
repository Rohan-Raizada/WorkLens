using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace WorkLens.Api.Authentication;

/// <summary>Builds authorization policies on demand for <see cref="HasPermissionAttribute"/> and the named Authenticated policy.</summary>
public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options)
    : DefaultAuthorizationPolicyProvider(options)
{
    public override Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (string.Equals(policyName, AuthConstants.AuthenticatedPolicyName, StringComparison.Ordinal))
        {
            var authenticatedPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
            return Task.FromResult<AuthorizationPolicy?>(authenticatedPolicy);
        }

        if (policyName.StartsWith(AuthConstants.PermissionPolicyPrefix, StringComparison.Ordinal))
        {
            var rawCodes = policyName[AuthConstants.PermissionPolicyPrefix.Length..];
            var codes = rawCodes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var permissionPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new PermissionRequirement(codes))
                .Build();

            return Task.FromResult<AuthorizationPolicy?>(permissionPolicy);
        }

        return base.GetPolicyAsync(policyName);
    }
}
