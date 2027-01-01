using WorkLens.Application.Projects;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class ProjectRulesTests
{
    private static readonly ProjectInput Valid =
        new("Billing Revamp", "BILL", "Internal", null, new DateOnly(2026, 1, 5), null, null, null);

    /// <summary>PRJ-S18: a code is 2 to 10 capitals or digits.</summary>
    [Theory]
    [Trait("Scenario", "PRJ-S18")]
    [InlineData("A", false)]
    [InlineData("AB", true)]
    [InlineData("ABCDEFGHIJ", true)]
    [InlineData("ABCDEFGHIJK", false)]
    [InlineData("ab-1", false)]
    public void Validate_ChecksTheCode(string code, bool isValid) => Check(Valid with { Code = code }, isValid);

    /// <summary>PRJ-S19: a name is 3 to 100 characters.</summary>
    [Theory]
    [Trait("Scenario", "PRJ-S19")]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Validate_ChecksTheNameLength(int length, bool isValid) =>
        Check(Valid with { Name = new string('n', length) }, isValid);

    /// <summary>PRJ-S20: a project may end the day it starts, not before.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S20")]
    public void Validate_ChecksTheDates()
    {
        ProjectRules.Validate(Valid with { EndDate = Valid.StartDate });

        var failure = Should.Throw<DomainException>(
            () => ProjectRules.Validate(Valid with { EndDate = Valid.StartDate!.Value.AddDays(-1) }));

        failure.ErrorCode.ShouldBe(ErrorCodes.PrjDatesInvalid);
    }

    /// <summary>PRJ-S21: an estimate is 0.5 to 100000 hours in half hours.</summary>
    [Theory]
    [Trait("Scenario", "PRJ-S21")]
    [InlineData("0", false)]
    [InlineData("0.5", true)]
    [InlineData("100000", true)]
    [InlineData("100000.5", false)]
    [InlineData("1.3", false)]
    public void Validate_ChecksTheEstimate(string hours, bool isValid) =>
        Check(Valid with { EstimatedHours = decimal.Parse(hours, System.Globalization.CultureInfo.InvariantCulture) }, isValid);

    private static void Check(ProjectInput input, bool isValid)
    {
        if (isValid)
        {
            Should.NotThrow(() => ProjectRules.Validate(input));
        }
        else
        {
            Should.Throw<DomainException>(() => ProjectRules.Validate(input));
        }
    }
}
