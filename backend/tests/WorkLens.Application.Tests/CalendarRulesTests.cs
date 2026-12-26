using WorkLens.Application.Calendar;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class CalendarRulesTests
{
    // Monday 4 January 2027.
    private static readonly DateOnly Monday = new(2027, 1, 4);

    private static readonly WeekOffRule[] Pune = [new("Saturday", [2, 4]), new("Sunday", [])];

    /// <summary>CFG-S49: with second and fourth Saturdays off, the first Saturday is a working day.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S49")]
    public void IsWeekOff_FollowsTheOccurrence()
    {
        var rules = WeekOffRules.Validate(Pune);

        WeekOffRules.IsWeekOff(rules, new DateOnly(2027, 1, 2)).ShouldBeFalse();
        WeekOffRules.IsWeekOff(rules, new DateOnly(2027, 1, 9)).ShouldBeTrue();
        WeekOffRules.IsWeekOff(rules, new DateOnly(2027, 1, 3)).ShouldBeTrue();
    }

    /// <summary>CFG-S54: a fifth Saturday rule does nothing in a month with four.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S54")]
    public void IsWeekOff_GivenAFifthOccurrenceThatDoesNotExist_IsAWorkingDay()
    {
        var rules = WeekOffRules.Validate([new("Saturday", [5])]);

        Enumerable.Range(0, 4).Select(week => new DateOnly(2027, 2, 6).AddDays(week * 7))
            .ShouldAllBe(day => !WeekOffRules.IsWeekOff(rules, day));
    }

    /// <summary>CFG-S55: more than three days, or the same day twice, is refused.</summary>
    [Theory]
    [Trait("Scenario", "CFG-S55")]
    [InlineData("Monday,Tuesday,Wednesday,Thursday")]
    [InlineData("Sunday,Sunday")]
    [InlineData("")]
    public void Validate_GivenABadSetOfDays_IsRefused(string days)
    {
        WeekOffRule[] rules = [.. days.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(day => new WeekOffRule(day, []))];

        var failure = Should.Throw<DomainException>(() => WeekOffRules.Validate(rules));

        failure.ErrorCode.ShouldBe(ErrorCodes.WeekOffInvalid);
    }

    /// <summary>CFG-S53: week-offs cannot change for weeks already gone.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S53")]
    public void EnsureNotPast_GivenLastWeek_IsRefused()
    {
        Should.NotThrow(() => WeekOffRules.EnsureNotPast(Monday, Monday.AddDays(3)));

        var failure = Should.Throw<DomainException>(
            () => WeekOffRules.EnsureNotPast(Monday.AddDays(-1), Monday.AddDays(3)));

        failure.ErrorCode.ShouldBe(ErrorCodes.SettingEffectiveDateInPast);
    }

    /// <summary>LVE-S03: a holiday belongs to the year being edited.</summary>
    [Fact]
    [Trait("Scenario", "LVE-S03")]
    public void Validate_GivenADateOutsideTheYear_IsRefused()
    {
        var input = new HolidayInput(Guid.NewGuid(), 2026, new DateOnly(2027, 1, 1), "New Year", "Public");

        var failure = Should.Throw<DomainException>(() => HolidayRules.Validate(input));

        failure.ErrorCode.ShouldBe(ErrorCodes.HolidayDateOutOfYear);
    }

    /// <summary>LVE-S08: copying keeps month and day, moving 29 February to the 28th.</summary>
    [Fact]
    [Trait("Scenario", "LVE-S08")]
    public void CopyDate_KeepsMonthAndDay()
    {
        HolidayRules.CopyDate(new DateOnly(2027, 12, 25), 2028).ShouldBe(new DateOnly(2028, 12, 25));
        HolidayRules.CopyDate(new DateOnly(2028, 2, 29), 2029).ShouldBe(new DateOnly(2029, 2, 28));
    }
}
