using WorkLens.Application.Employees;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class EmployeeSelfServiceRulesTests
{
    /// <summary>EMP-S05: a search needs 2 to 100 characters.</summary>
    [Theory]
    [Trait("Scenario", "EMP-S05")]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void Search_ChecksTheLength(int length, bool isValid)
    {
        var failure = Record.Exception(
            () => EmployeeSearchRules.Validate(new EmployeeQuery(new string('a', length))));

        (failure is null).ShouldBe(isValid);
    }

    /// <summary>A directory sorts only by the listed fields.</summary>
    [Theory]
    [InlineData("name:desc", true)]
    [InlineData("salary:asc", false)]
    public void Search_ChecksTheSortField(string sort, bool isValid)
    {
        var failure = Record.Exception(() => EmployeeSearchRules.Validate(new EmployeeQuery { Sort = sort }));

        (failure is null).ShouldBe(isValid);
    }

    /// <summary>EMP-S81: a preferred name has at most 50 characters.</summary>
    [Theory]
    [Trait("Scenario", "EMP-S81")]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void Profile_ChecksThePreferredName(int length, bool isValid)
    {
        var failure = Record.Exception(
            () => ProfileRules.Validate(new ProfileChanges(new string('a', length), null)));

        (failure is null).ShouldBe(isValid);
    }

    /// <summary>EMP-S82: a phone number is international format, or empty to clear it.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S82")]
    public void Profile_ChecksThePhoneNumber()
    {
        ProfileRules.Validate(new ProfileChanges(null, "+919812345678")).Phone.ShouldBe("+919812345678");
        ProfileRules.Validate(new ProfileChanges(null, "")).Phone.ShouldBeNull();
        Should.Throw<DomainException>(() => ProfileRules.Validate(new ProfileChanges(null, "98123")));
    }
}
