namespace WorkLens.Api.RateLimiting;

/// <summary>Named attempt limits from the authentication spec (AUTH-01 rule 8, AUTH-04 rule 7).</summary>
public static class RateLimitPolicies
{
    public const string Login = "login";
    public const string PasswordChange = "password-change";

    public const int LoginPermits = 10;
    public const int PasswordChangePermits = 10;

    public static readonly TimeSpan LoginWindow = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan PasswordChangeWindow = TimeSpan.FromHours(1);
}
