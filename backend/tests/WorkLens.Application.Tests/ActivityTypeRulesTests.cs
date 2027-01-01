using WorkLens.Application.ActivityTypes;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class ActivityTypeRulesTests
{
    private static readonly ActivityTypeInput Valid =
        new("TOWN_HALL", "Town hall", "CompanyActivity", null, true, false, true, 60);

    /// <summary>CFG-S20: mandatory time cannot also be time that does not count as work.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S20")]
    public void Validate_GivenMandatoryButNotWork_IsRefused()
    {
        var input = Valid with { Mandatory = true, CountsAsWork = false };

        var failure = Should.Throw<DomainException>(() => ActivityTypeRules.Validate(input));

        failure.ErrorCode.ShouldBe(ErrorCodes.ActivityFlagsInvalid);
    }

    /// <summary>CFG-S27: a default duration is 15 to 1440 minutes in steps of five.</summary>
    [Theory]
    [Trait("Scenario", "CFG-S27")]
    [InlineData(7)]
    [InlineData(17)]
    [InlineData(1500)]
    public void Validate_GivenABadDuration_IsRefused(int minutes)
    {
        var input = Valid with { DefaultDurationMinutes = minutes };

        var failure = Should.Throw<DomainException>(() => ActivityTypeRules.Validate(input));

        failure.ErrorCode.ShouldBe(ErrorCodes.ValidationFailed);
    }
}
