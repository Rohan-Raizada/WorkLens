namespace WorkLens.Application.Settings;

/// <summary>Every setting with its default and range (CFG-03 rule table).</summary>
public static class SettingCatalog
{
    public const string On = "true";
    public const string Off = "false";
    private const decimal Quarter = 0.25m;

    public static IReadOnlyList<SettingDefinition> All { get; } =
    [
        new(SettingKeys.DailyHourLimit, "24", 1, 24, Quarter),
        new(SettingKeys.DailyHourWarning, "10", Quarter, 24, Quarter),
        new(SettingKeys.EditWindowDays, "7", 0, 90),
        new(SettingKeys.SelfAssignEnabled, On),
        new(SettingKeys.EscalationDays, "2", 1, 30),
        new(SettingKeys.MinPasswordLength, "12", 8, 64),
        new(SettingKeys.RequireUpper, On),
        new(SettingKeys.RequireLower, On),
        new(SettingKeys.RequireDigit, On),
        new(SettingKeys.RequireSymbol, On),
    ];

    public static IReadOnlyDictionary<string, string> Defaults() =>
        All.ToDictionary(entry => entry.Key, entry => entry.Default, StringComparer.Ordinal);
}
