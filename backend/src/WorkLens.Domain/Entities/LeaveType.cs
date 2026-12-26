using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>A kind of leave and the rules it follows (CFG-05).</summary>
public sealed class LeaveType : AuditableEntityBase
{
    public required string Code { get; init; }

    public required string Name { get; set; }

    public required LeaveBehavior Behavior { get; set; }

    public bool RequiresApproval { get; set; }

    public bool DeductsFromBalance { get; set; }

    public bool AllowHalfDay { get; set; }

    public bool AllowNegativeBalance { get; set; }

    public int? ReasonRequiredAfterDays { get; set; }

    public decimal CarryForwardDays { get; set; }

    public bool IsActive { get; set; } = true;
}
