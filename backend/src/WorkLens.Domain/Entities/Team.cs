using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>A group of employees with an optional lead (EMP-05). Never hard deleted.</summary>
public sealed class Team : AuditableEntityBase
{
    public required string Name { get; set; }

    public string? Description { get; set; }

    public Guid? LeadId { get; set; }

    public bool IsActive { get; set; } = true;
}
