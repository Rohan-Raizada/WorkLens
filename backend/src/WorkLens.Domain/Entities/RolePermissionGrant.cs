namespace WorkLens.Domain.Entities;

/// <summary>Join entity granting a permission to a role.</summary>
public sealed class RolePermissionGrant
{
    public required Guid RoleId { get; init; }

    public Role Role { get; init; } = null!;

    public required Guid PermissionId { get; init; }

    public PermissionEntry Permission { get; init; } = null!;
}
