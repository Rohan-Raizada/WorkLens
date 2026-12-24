namespace WorkLens.Application.Authentication;

/// <summary>Stable codes naming each password rule that was broken.</summary>
public static class PasswordViolations
{
    public const string MinLength = "MIN_LENGTH";
    public const string MaxLength = "MAX_LENGTH";
    public const string RequiresUpper = "REQUIRES_UPPER";
    public const string RequiresLower = "REQUIRES_LOWER";
    public const string RequiresDigit = "REQUIRES_DIGIT";
    public const string RequiresSymbol = "REQUIRES_SYMBOL";
    public const string ContainsUserInfo = "CONTAINS_USER_INFO";
}
