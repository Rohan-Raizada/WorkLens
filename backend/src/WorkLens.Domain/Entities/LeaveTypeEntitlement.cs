using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>Days granted per year, from the given calendar year on.</summary>
public sealed class LeaveTypeEntitlement : AuditableEntityBase
{
    public required Guid LeaveTypeId { get; init; }

    public required int FromYear { get; init; }

    public required decimal Days { get; set; }
}
