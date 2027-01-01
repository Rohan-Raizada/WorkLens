namespace WorkLens.Infrastructure.Authentication;

/// <summary>Authentication lifetime, cache, and lockout settings loaded from configuration.</summary>
public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public int RefreshIdleDays { get; set; } = 7;

    public int RefreshAbsoluteDays { get; set; } = 30;

    public int RefreshRaceGraceSeconds { get; set; } = 10;

    public int PermissionCacheSeconds { get; set; } = 60;

    public int MaxFailedLoginAttempts { get; set; } = 5;

    public int LockoutMinutes { get; set; } = 15;
}
