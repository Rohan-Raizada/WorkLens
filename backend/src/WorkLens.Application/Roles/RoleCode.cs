using System.Globalization;
using System.Text;

namespace WorkLens.Application.Roles;

/// <summary>Builds a role's fixed code from its first name, for example "Team Lead" to "team-lead".</summary>
public static class RoleCode
{
    private const string Fallback = "role";

    public static string From(string name)
    {
        var slug = new StringBuilder();
        foreach (var character in name.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                slug.Append(character);
            }
            else if (slug.Length > 0 && slug[^1] != '-')
            {
                slug.Append('-');
            }
        }

        var trimmed = slug.ToString().Trim('-');
        return trimmed.Length == 0 ? Fallback : trimmed;
    }

    /// <summary>Adds a number when the code was used before, including by a deleted role.</summary>
    public static string FirstFree(string slug, IReadOnlyCollection<string> taken)
    {
        var candidate = slug;
        var number = 1;
        while (taken.Contains(candidate, StringComparer.OrdinalIgnoreCase))
        {
            number++;
            candidate = string.Create(CultureInfo.InvariantCulture, $"{slug}-{number}");
        }

        return candidate;
    }
}
