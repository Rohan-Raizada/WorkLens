using System.Globalization;
using WorkLens.Shared;

namespace WorkLens.Application.Settings;

/// <summary>Checks a batch of changes against the values they would replace (CFG-03 rules 1 and 2).</summary>
public static class SettingRules
{
    public const string FormatCode = "FORMAT";
    private const int RequiredCharacterKinds = 3;

    /// <returns>Every setting as it would be after the change, with numbers written one way.</returns>
    public static IReadOnlyDictionary<string, string> Validate(
        IReadOnlyDictionary<string, string> current,
        IReadOnlyDictionary<string, string> changes)
    {
        var next = new Dictionary<string, string>(current, StringComparer.Ordinal);
        foreach (var (key, value) in changes)
        {
            var definition = SettingCatalog.All.FirstOrDefault(entry => string.Equals(entry.Key, key, StringComparison.Ordinal))
                ?? throw Refused(ErrorCodes.SettingUnknown, key);
            next[key] = Normalize(definition, value);
        }

        EnsureWarningWithinLimit(next);
        EnsureStrongEnough(next);
        return next;
    }

    private static string Normalize(SettingDefinition definition, string value)
    {
        if (definition.IsToggle)
        {
            return value is SettingCatalog.On or SettingCatalog.Off
                ? value
                : throw Refused(ErrorCodes.SettingOutOfRange, definition.Key);
        }

        var isNumber = decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number);
        return isNumber && number >= definition.Min && number <= definition.Max && number % definition.Step == 0
            ? number.ToString("0.##", CultureInfo.InvariantCulture)
            : throw Refused(ErrorCodes.SettingOutOfRange, definition.Key);
    }

    private static void EnsureWarningWithinLimit(Dictionary<string, string> values)
    {
        var warning = decimal.Parse(values[SettingKeys.DailyHourWarning], CultureInfo.InvariantCulture);
        var limit = decimal.Parse(values[SettingKeys.DailyHourLimit], CultureInfo.InvariantCulture);
        if (warning > limit)
        {
            throw Refused(ErrorCodes.SettingCrossFieldInvalid, SettingKeys.DailyHourWarning);
        }
    }

    private static void EnsureStrongEnough(Dictionary<string, string> values)
    {
        string[] kinds =
            [SettingKeys.RequireUpper, SettingKeys.RequireLower, SettingKeys.RequireDigit, SettingKeys.RequireSymbol];
        if (kinds.Count(key => string.Equals(values[key], SettingCatalog.On, StringComparison.Ordinal)) < RequiredCharacterKinds)
        {
            throw new DomainException(ErrorCodes.PasswordPolicyTooWeak);
        }
    }

    private static DomainException Refused(string errorCode, string key) =>
        DomainException.ForField(errorCode, key, [FormatCode]);
}
