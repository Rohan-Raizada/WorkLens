namespace WorkLens.Application.LeaveTypes;

public sealed record LeaveTypeSummary
{
    public required Guid Id { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }

    public required string Behavior { get; init; }

    public required bool RequiresApproval { get; init; }

    public required bool DeductsFromBalance { get; init; }

    public required bool AllowHalfDay { get; init; }

    public required bool AllowNegativeBalance { get; init; }

    public int? ReasonRequiredAfterDays { get; init; }

    public required decimal CarryForwardDays { get; init; }

    public required IReadOnlyList<LeaveEntitlement> Entitlements { get; init; }

    public required bool IsActive { get; init; }

    public required string Version { get; init; }
}
