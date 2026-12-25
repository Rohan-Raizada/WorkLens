using WorkLens.Application.Authentication;
using WorkLens.Application.Settings;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class SettingRulesTests
{
    /// <summary>CFG-S33: a value outside its range is refused.</summary>
    [Theory]
    [Trait("Scenario", "CFG-S33")]
    [InlineData(SettingKeys.DailyHourWarning, "25")]
    [InlineData(SettingKeys.DailyHourLimit, "0")]
    [InlineData(SettingKeys.DailyHourLimit, "7.3")]
    [InlineData(SettingKeys.EditWindowDays, "1.5")]
    [InlineData(SettingKeys.RequireDigit, "yes")]
    public void Validate_GivenABadValue_IsRefused(string key, string value)
    {
        var failure = Should.Throw<DomainException>(() => Validate((key, value)));

        failure.ErrorCode.ShouldBe(ErrorCodes.SettingOutOfRange);
    }

    /// <summary>CFG-S34: the daily warning cannot be above the daily limit.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S34")]
    public void Validate_GivenAWarningAboveTheLimit_IsRefused()
    {
        var failure = Should.Throw<DomainException>(() => Validate((SettingKeys.DailyHourLimit, "8")));

        failure.ErrorCode.ShouldBe(ErrorCodes.SettingCrossFieldInvalid);
    }

    /// <summary>CFG-S39: at least three of the four kinds of character stay required.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S39")]
    public void Validate_GivenOnlyTwoRequiredKinds_IsRefused()
    {
        var failure = Should.Throw<DomainException>(
            () => Validate((SettingKeys.RequireDigit, "false"), (SettingKeys.RequireSymbol, "false")));

        failure.ErrorCode.ShouldBe(ErrorCodes.PasswordPolicyTooWeak);
    }

    /// <summary>CFG-S40: only known settings can be saved.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S40")]
    public void Validate_GivenAnUnknownKey_IsRefused()
    {
        var failure = Should.Throw<DomainException>(() => Validate(("worklog.nothing", "1")));

        failure.ErrorCode.ShouldBe(ErrorCodes.SettingUnknown);
    }

    /// <summary>Password rules follow the saved settings.</summary>
    [Fact]
    public void FindViolations_FollowsTheGivenRules()
    {
        var rules = PasswordRules.Default with { MinLength = 20, RequireSymbol = false };

        var violations = PasswordPolicy.FindViolations("Abcdefghij12345", "x@y.z", "Q", rules);

        violations.ShouldBe([PasswordViolations.MinLength]);
    }

    private static void Validate(params (string Key, string Value)[] changes) =>
        SettingRules.Validate(
            SettingCatalog.Defaults(),
            changes.ToDictionary(change => change.Key, change => change.Value, StringComparer.Ordinal));
}
