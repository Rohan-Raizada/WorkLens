using WorkLens.Application.LeaveTypes;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class LeaveTypeRulesTests
{
    private const int Year = 2026;

    private static readonly LeaveTypeInput Casual =
        new("CASUAL", "Casual", "Standard", true, true, true, false, null, 0, 12m, Year);

    /// <summary>CFG-S66: an informational type can need no approval and no balance.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S66")]
    public void Validate_GivenInformationalWithApproval_IsRefused()
    {
        var input = Casual with { Behavior = "Informational", DeductsFromBalance = false, AnnualEntitlementDays = null };

        var failure = Should.Throw<DomainException>(() => LeaveTypeRules.Validate(input, Year));

        failure.ErrorCode.ShouldBe(ErrorCodes.LeaveTypeFlagsConflict);
    }

    /// <summary>CFG-S70: an entitlement is counted in half days.</summary>
    [Theory]
    [Trait("Scenario", "CFG-S70")]
    [InlineData("12.5", true)]
    [InlineData("12.25", false)]
    [InlineData("366", true)]
    [InlineData("366.5", false)]
    public void Validate_ChecksTheEntitlementStep(string days, bool isValid)
    {
        var input = Casual with
        {
            AnnualEntitlementDays = decimal.Parse(days, System.Globalization.CultureInfo.InvariantCulture),
        };

        Check(input, isValid);
    }

    /// <summary>Past years are never rewritten.</summary>
    [Fact]
    public void Validate_GivenAPastYear_IsRefused() => Check(Casual with { EffectiveFromYear = Year - 1 }, false);

    /// <summary>Comp-off is earned, so it takes no yearly entitlement.</summary>
    [Fact]
    public void Validate_GivenCompOffWithEntitlement_IsRefused() => Check(Casual with { Behavior = "CompOff" }, false);

    private static void Check(LeaveTypeInput input, bool isValid)
    {
        if (isValid)
        {
            Should.NotThrow(() => LeaveTypeRules.Validate(input, Year));
        }
        else
        {
            Should.Throw<DomainException>(() => LeaveTypeRules.Validate(input, Year));
        }
    }
}
