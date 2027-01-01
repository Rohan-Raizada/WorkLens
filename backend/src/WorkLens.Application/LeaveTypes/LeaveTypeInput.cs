namespace WorkLens.Application.LeaveTypes;

/// <summary>What is entered for a leave type. The entitlement applies from the given year on.</summary>
public sealed record LeaveTypeInput(
    string? Code,
    string? Name,
    string? Behavior,
    bool RequiresApproval,
    bool DeductsFromBalance,
    bool AllowHalfDay,
    bool AllowNegativeBalance,
    int? ReasonRequiredAfterDays,
    decimal CarryForwardDays,
    decimal? AnnualEntitlementDays,
    int? EffectiveFromYear);
