using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>Represents a single permission code synchronized from <see cref="Constants.PermissionCatalog"/>.</summary>
public sealed class PermissionEntry : EntityBase
{
    public required string Code { get; init; }

    public required string GroupName { get; set; }

    public required string Description { get; set; }
}
