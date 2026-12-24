using Microsoft.AspNetCore.Authorization;

namespace WorkLens.Api.Authentication;

/// <summary>Requires the caller to hold at least one of the listed permission codes.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class HasPermissionAttribute : AuthorizeAttribute
{
    public HasPermissionAttribute(params string[] permissions)
    {
        Policy = $"{AuthConstants.PermissionPolicyPrefix}{string.Join(',', permissions)}";
    }
}
