using Microsoft.AspNetCore.Authorization;

namespace WorkLens.Api.Authentication;

/// <summary>Authorization requirement satisfied when the caller holds any of the required permission codes.</summary>
public sealed class PermissionRequirement(IReadOnlyList<string> allowedPermissions) : IAuthorizationRequirement
{
    public IReadOnlyList<string> AllowedPermissions { get; } = allowedPermissions;
}
