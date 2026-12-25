using WorkLens.Application.Categories;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class CategoryRulesTests
{
    /// <summary>CFG-S02: a code is upper case; a lower-case one is refused rather than changed.</summary>
    [Theory]
    [Trait("Scenario", "CFG-S02")]
    [InlineData("development")]
    [InlineData("1ST")]
    [InlineData("A")]
    public void Validate_GivenABadCode_IsRefused(string code)
    {
        var failure = Should.Throw<DomainException>(
            () => CategoryRules.Validate(new CategoryInput(code, "Development", null, 0)));

        failure.ErrorCode.ShouldBe(ErrorCodes.ValidationFailed);
    }
}
