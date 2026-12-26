using System.Text.RegularExpressions;
using WorkLens.Domain.Entities;
using WorkLens.Shared;

namespace WorkLens.Application.LeaveTypes;

/// <summary>Field checks for leave types (CFG-05 rules 1 to 5).</summary>
public static partial class LeaveTypeRules
{
    public const string FormatCode = "FORMAT";
    private const int MinName = 2;
    private const int MaxName = 60;
    private const int MaxReasonDays = 30;
    private const decimal MaxDays = 366m;
    private const decimal DayStep = 0.5m;

    public static LeaveTypeInput Validate(LeaveTypeInput input, int currentYear)
    {
        var code = input.Code ?? string.Empty;
        Require(CodePattern().IsMatch(code), "code");
        var name = (input.Name ?? string.Empty).Trim();
        Require(name.Length is >= MinName and <= MaxName && !name.Any(char.IsControl), "name");
        Require(Enum.GetNames<LeaveBehavior>().Contains(input.Behavior, StringComparer.Ordinal), "behavior");
        Require(input.ReasonRequiredAfterDays is null or (>= 1 and <= MaxReasonDays), "reasonRequiredAfterDays");
        Require(IsDays(input.CarryForwardDays), "carryForwardDays");
        RequireEntitlement(input, currentYear);
        RequireFlags(input, Enum.Parse<LeaveBehavior>(input.Behavior!));
        return input with { Code = code, Name = name };
    }

    private static void RequireEntitlement(LeaveTypeInput input, int currentYear)
    {
        if (input.AnnualEntitlementDays is { } days)
        {
            Require(IsDays(days), "annualEntitlementDays");
            Require(input.EffectiveFromYear >= currentYear && input.EffectiveFromYear <= currentYear + 1, "effectiveFromYear");
        }
    }

    private static void RequireFlags(LeaveTypeInput input, LeaveBehavior behavior)
    {
        var isConflict = behavior switch
        {
            LeaveBehavior.Informational => input.RequiresApproval || input.DeductsFromBalance,
            LeaveBehavior.CompOff => !input.DeductsFromBalance || input.AnnualEntitlementDays is not null,
            _ => false,
        };
        if (isConflict)
        {
            throw new DomainException(ErrorCodes.LeaveTypeFlagsConflict);
        }
    }

    private static bool IsDays(decimal days) => days is >= 0 and <= MaxDays && days % DayStep == 0;

    private static void Require(bool isValid, string field)
    {
        if (!isValid)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, field, [FormatCode]);
        }
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]{1,39}$", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex CodePattern();
}
