namespace WorkLens.Application.Authentication;

/// <summary>Password rules (AUTH-04). The changeable ones come from application settings (CFG-03).</summary>
public static class PasswordPolicy
{
    public const int MaxLength = 128;
    private const int MinUserInfoLength = 4;

    public static IReadOnlyList<string> FindViolations(
        string password,
        string email,
        string displayName,
        PasswordRules? settings = null)
    {
        var required = settings ?? PasswordRules.Default;
        (bool IsBroken, string Code)[] rules =
        [
            (password.Length < required.MinLength, PasswordViolations.MinLength),
            (password.Length > MaxLength, PasswordViolations.MaxLength),
            (required.RequireUpper && !password.Any(char.IsUpper), PasswordViolations.RequiresUpper),
            (required.RequireLower && !password.Any(char.IsLower), PasswordViolations.RequiresLower),
            (required.RequireDigit && !password.Any(char.IsDigit), PasswordViolations.RequiresDigit),
            (required.RequireSymbol && password.All(char.IsLetterOrDigit), PasswordViolations.RequiresSymbol),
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
