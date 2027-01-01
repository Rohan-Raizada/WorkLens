using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>A kind of work used on logs (CFG-01). Categories are deactivated, never deleted.</summary>
public sealed class WorkCategory : AuditableEntityBase
{
    public required string Code { get; init; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;
}
