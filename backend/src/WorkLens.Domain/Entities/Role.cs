using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>A role is a named bundle of permissions managed in the role editor (EMP-08).</summary>
public sealed class Role : AuditableEntityBase
{
    public required string Name { get; set; }

    /// <summary>A fixed identifier made from the first name. Renaming the role does not change it.</summary>
    public required string Code { get; init; }

    public string Description { get; set; } = string.Empty;

    public bool IsSystemProtected { get; init; }

    /// <summary>Only one active person can hold the role, such as the CEO.</summary>
    public bool IsSingleHolder { get; set; }

    public int PermissionVersion { get; set; } = 1;

    public ICollection<RolePermissionGrant> RolePermissions { get; } = [];
}
