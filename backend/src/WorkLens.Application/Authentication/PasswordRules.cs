using System.Globalization;
using WorkLens.Application.Settings;

namespace WorkLens.Application.Authentication;

/// <summary>The password rules an administrator can change (CFG-03).</summary>
public sealed record PasswordRules(
    int MinLength,
    bool RequireUpper,
    bool RequireLower,
    bool RequireDigit,
    bool RequireSymbol)
{
    public static PasswordRules Default { get; } = From(SettingCatalog.Defaults());

    public static PasswordRules From(IReadOnlyDictionary<string, string> values) => new(
        int.Parse(values[SettingKeys.MinPasswordLength], CultureInfo.InvariantCulture),
string.Equals(values[SettingKeys.RequireUpper], SettingCatalog.On, StringComparison.Ordinal),
string.Equals(values[SettingKeys.RequireLower], SettingCatalog.On, StringComparison.Ordinal),
string.Equals(values[SettingKeys.RequireDigit], SettingCatalog.On, StringComparison.Ordinal),
string.Equals(values[SettingKeys.RequireSymbol], SettingCatalog.On, StringComparison.Ordinal));
}
