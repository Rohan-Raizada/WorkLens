namespace WorkLens.Application.Settings;

/// <summary>The settings that exist. Consumers use these, never the text.</summary>
public static class SettingKeys
{
    public const string DailyHourLimit = "worklog.dailyHourLimit";
    public const string DailyHourWarning = "worklog.dailyHourWarning";
    public const string EditWindowDays = "worklog.editWindowDays";
    public const string SelfAssignEnabled = "task.selfAssignEnabled";
    public const string EscalationDays = "blocker.escalationWorkingDays";
    public const string MinPasswordLength = "security.password.minLength";
    public const string RequireUpper = "security.password.requireUpper";
    public const string RequireLower = "security.password.requireLower";
    public const string RequireDigit = "security.password.requireDigit";
    public const string RequireSymbol = "security.password.requireSymbol";
}
