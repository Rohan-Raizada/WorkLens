using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>A kind of blocker people can raise (CFG-06).</summary>
public sealed class BlockerType : AuditableEntityBase
{
    public required string Code { get; init; }

    public required string Name { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
