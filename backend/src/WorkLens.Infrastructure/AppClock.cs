namespace WorkLens.Infrastructure;

/// <summary>The system clock read in the application's time zone, so "today" does not depend on the server.</summary>
public sealed class AppClock(TimeZoneInfo zone) : TimeProvider
{
    public const string SettingName = "App:TimeZone";
    public const string DefaultZoneId = "Asia/Kolkata";

    public override TimeZoneInfo LocalTimeZone => zone;
}
