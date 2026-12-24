using WorkLens.Application.Authentication;

namespace WorkLens.Application.Tests;

public class PasswordPolicyTests
{
    private const string Email = "meera.nair@worklens.test";
    private const string Name = "Meera Nair";

    /// <summary>AUTH-S51: eleven characters is too short and twelve is accepted.</summary>
    [Theory]
    [Trait("Scenario", "AUTH-S51")]
    [InlineData("Ab1!efghijk", true)]
    [InlineData("Ab1!efghijkl", false)]
    public void FindViolations_AtMinimumLength(string password, bool expectViolation)
    {
        PasswordPolicy.FindViolations(password, Email, Name)
            .Contains(PasswordViolations.MinLength, StringComparer.Ordinal).ShouldBe(expectViolation);
    }

    /// <summary>AUTH-S52: 128 characters is accepted and 129 is rejected.</summary>
    [Theory]
    [Trait("Scenario", "AUTH-S52")]
    [InlineData(128, false)]
    [InlineData(129, true)]
    public void FindViolations_AtMaximumLength(int length, bool expectViolation)
    {
        var password = "Ab1!" + new string('x', length - 4);

        PasswordPolicy.FindViolations(password, Email, Name)
            .Contains(PasswordViolations.MaxLength, StringComparer.Ordinal).ShouldBe(expectViolation);
    }

    /// <summary>AUTH-S53: each missing kind of character is reported by its own code.</summary>
    [Theory]
    [Trait("Scenario", "AUTH-S53")]
    [InlineData("lowercase1!only", PasswordViolations.RequiresUpper)]
    [InlineData("UPPERCASE1!ONLY", PasswordViolations.RequiresLower)]
    [InlineData("NoDigitsHere!!", PasswordViolations.RequiresDigit)]
    [InlineData("NoSymbolsHere12", PasswordViolations.RequiresSymbol)]
    public void FindViolations_GivenMissingCharacterKind(string password, string expected)
    {
        string.Join(',', PasswordPolicy.FindViolations(password, Email, Name)).ShouldBe(expected);
    }

    /// <summary>AUTH-S54: a password containing the email name or the person's name is rejected.</summary>
    [Theory]
    [Trait("Scenario", "AUTH-S54")]
    [InlineData("Xy1!meera.nair-zz")]
    [InlineData("Xy1!-MEERA-qwerty")]
    public void FindViolations_GivenUserInformation(string password)
    {
        PasswordPolicy.FindViolations(password, Email, Name).Contains(PasswordViolations.ContainsUserInfo, StringComparer.Ordinal).ShouldBeTrue();
    }
}
