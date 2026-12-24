using WorkLens.Application.Authentication;
using WorkLens.Shared;

namespace WorkLens.Application.Tests;

public class AuthenticationInputTests
{
    /// <summary>
    /// AUTH-S02 (Authentication — Login): Emails entered with mixed casing and leading/trailing spaces
    /// normalize to the same lowercase trimmed address.
    /// </summary>
    [Fact]
    [Trait("Scenario", "AUTH-S02")]
    public void ValidateAndNormalize_GivenMixedCaseAndPaddedEmail_NormalizesEmail()
    {
        var loginRequest = new LoginRequest("  Rohan.Raizada@WorkLens.App  ", "SomePassword123!");

        var validationResult = LoginInputValidator.ValidateAndNormalize(loginRequest);

        validationResult.IsSuccess.ShouldBeTrue();
        validationResult.Value.Email.ShouldBe("rohan.raizada@worklens.app");
        validationResult.Value.Password.ShouldBe("SomePassword123!");
    }

    /// <summary>
    /// AUTH-S06 (Authentication — Login): Missing email, missing password, email over 254 chars,
    /// or password over 128 chars fail immediately with VALIDATION_FAILED.
    /// </summary>
    [Theory]
    [Trait("Scenario", "AUTH-S06")]
    [InlineData("", "valid-password")]
    [InlineData("user@company.com", "")]
    [InlineData("not-an-email", "valid-password")]
    public void ValidateAndNormalize_GivenInvalidCredentialsShape_ReturnsValidationFailed(string email, string password)
    {
        var validationResult = LoginInputValidator.ValidateAndNormalize(new LoginRequest(email, password));

        validationResult.IsFailure.ShouldBeTrue();
        validationResult.Error.Code.ShouldBe(ErrorCodes.ValidationFailed);
    }

    [Fact]
    public void ValidateAndNormalize_GivenOverlongEmailOrPassword_ReturnsValidationFailed()
    {
        var overlongEmail = $"{new string('a', 245)}@company.com";
        var overlongPassword = new string('x', 129);

        LoginInputValidator.ValidateAndNormalize(new LoginRequest(overlongEmail, "valid")).IsFailure.ShouldBeTrue();
        LoginInputValidator.ValidateAndNormalize(new LoginRequest("user@company.com", overlongPassword)).IsFailure.ShouldBeTrue();
    }

    /// <summary>
    /// AUTH-S10 (Authentication — Login): External or protocol-relative return URLs are rejected
    /// and replaced with the safe root path "/" to prevent open redirects.
    /// </summary>
    [Theory]
    [Trait("Scenario", "AUTH-S10")]
    [InlineData("//evil.com")]
    [InlineData("https://evil.com/phish")]
    [InlineData("/\\evil.com")]
    [InlineData("")]
    public void Resolve_GivenUnsafeReturnUrl_FallsBackToRoot(string unsafeReturnUrl)
    {
        SafeReturnUrlValidator.Resolve(unsafeReturnUrl).ShouldBe("/");
    }

    [Fact]
    public void Resolve_GivenLocalRelativeReturnUrl_PreservesOriginalPath()
    {
        SafeReturnUrlValidator.Resolve("/tasks?status=TODO").ShouldBe("/tasks?status=TODO");
    }
}
