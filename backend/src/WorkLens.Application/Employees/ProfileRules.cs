using System.Text.RegularExpressions;
using WorkLens.Shared;

namespace WorkLens.Application.Employees;

/// <summary>Field checks for a profile (EMP-06 rule 1).</summary>
public static partial class ProfileRules
{
    private const int MaxName = 50;

    public static ProfileChanges Validate(ProfileChanges changes)
    {
        var name = changes.PreferredName?.Trim() ?? string.Empty;
        if (name.Length > MaxName || name.Any(char.IsControl))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "preferredName", ["LENGTH"]);
        }

        var phone = changes.Phone?.Trim() ?? string.Empty;
        if (phone.Length > 0 && !E164().IsMatch(phone))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "phone", ["FORMAT"]);
        }

        return new ProfileChanges(name.Length > 0 ? name : null, phone.Length > 0 ? phone : null);
    }

    [GeneratedRegex(@"^\+[1-9][0-9]{6,14}$", RegexOptions.None, matchTimeoutMilliseconds: 100)]
    private static partial Regex E164();
}
