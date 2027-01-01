using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>Effective-dated reporting line between an employee and their manager (decision B4).</summary>
public sealed class EmployeeManagerAssignment : AuditableEntityBase
{
    public required Guid EmployeeId { get; init; }

    public Employee Employee { get; init; } = null!;

    public required Guid ManagerId { get; init; }

    public Employee Manager { get; init; } = null!;

    public required DateOnly EffectiveFrom { get; set; }

    public DateOnly? EffectiveTo { get; set; }
}
