namespace WorkLens.Application.Authentication;

/// <summary>Default password rules (AUTH-04). They move to application settings with CFG-03.</summary>
public static class PasswordPolicy
{
    public const int MinLength = 12;
    public const int MaxLength = 128;
    private const int MinUserInfoLength = 4;

    public static IReadOnlyList<string> FindViolations(string password, string email, string displayName)
    {
        (bool IsBroken, string Code)[] rules =
        [
            (password.Length < MinLength, PasswordViolations.MinLength),
            (password.Length > MaxLength, PasswordViolations.MaxLength),
            (!password.Any(char.IsUpper), PasswordViolations.RequiresUpper),
            (!password.Any(char.IsLower), PasswordViolations.RequiresLower),
            (!password.Any(char.IsDigit), PasswordViolations.RequiresDigit),
            (password.All(char.IsLetterOrDigit), PasswordViolations.RequiresSymbol),
            (ContainsUserInfo(password, email, displayName), PasswordViolations.ContainsUserInfo),
        ];

        return rules.Where(rule => rule.IsBroken).Select(rule => rule.Code).ToList();
    }

    private static bool ContainsUserInfo(string password, string email, string displayName)
    {
        var emailName = email.Split('@')[0];
        return displayName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Append(emailName)
            .Where(part => part.Length >= MinUserInfoLength)
            .Any(part => password.Contains(part, StringComparison.OrdinalIgnoreCase));
    }
}
