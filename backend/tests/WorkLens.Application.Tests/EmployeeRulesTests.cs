using WorkLens.Application.Authentication;
using WorkLens.Application.Employees;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class EmployeeRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 25);

    private static NewEmployeeInput Input() => new("Asha", "Rao", "asha@worklens.test", Today, [Guid.NewGuid()]);

    /// <summary>EMP-S18: a first name may have 50 characters and no more.</summary>
    [Theory]
    [Trait("Scenario", "EMP-S18")]
    [InlineData(50, true)]
    [InlineData(51, false)]
    public void Validate_ChecksTheNameLength(int length, bool isValid)
    {
        var input = Input() with { FirstName = new string('a', length) };

        var failure = Record.Exception(() => EmployeeRules.Validate(input, Today));

        (failure is null).ShouldBe(isValid);
    }

    /// <summary>EMP-S19: the joining date may be at most a year ahead.</summary>
    [Theory]
    [Trait("Scenario", "EMP-S19")]
    [InlineData(365, true)]
    [InlineData(366, false)]
    public void Validate_ChecksTheJoiningDate(int daysAhead, bool isValid)
    {
        var input = Input() with { JoiningDate = Today.AddDays(daysAhead) };

        var failure = Record.Exception(() => EmployeeRules.Validate(input, Today));

        (failure as DomainException)?.ErrorCode.ShouldBe(ErrorCodes.EmpJoiningDateInvalid);
        (failure is null).ShouldBe(isValid);
    }

    /// <summary>EMP-S20: at least one role is required.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S20")]
    public void Validate_GivenNoRoles_IsRefused()
    {
        var failure = Should.Throw<DomainException>(
            () => EmployeeRules.Validate(Input() with { RoleIds = [] }, Today));

        failure.ErrorCode.ShouldBe(ErrorCodes.ValidationFailed);
        failure.FieldErrors!.ShouldContainKey(EmployeeRules.RoleIdsField);
    }

    [Fact]
    public void Validate_StoresTheEmailInLowerCase() =>
        EmployeeRules.Validate(Input() with { Email = " Asha@WorkLens.TEST " }, Today)
            .Email.ShouldBe("asha@worklens.test");

    [Fact]
    public void TemporaryPassword_MeetsThePasswordPolicyAndDiffersEachTime()
    {
        var passwords = Enumerable.Range(0, 200).Select(_ => TemporaryPassword.Generate()).ToList();

        passwords.ShouldAllBe(password => PasswordPolicy.FindViolations(password, "x@y.z", "Q").Count == 0);
        passwords.Distinct(StringComparer.Ordinal).Count().ShouldBe(passwords.Count);
    }
}
