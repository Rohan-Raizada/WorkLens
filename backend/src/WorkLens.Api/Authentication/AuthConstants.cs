namespace WorkLens.Api.Authentication;

/// <summary>Constants for authentication cookies, CSRF header, and JWT claim names.</summary>
public static class AuthConstants
{
    public const string RefreshCookieName = "wl_rt";
    public const string RefreshCookiePath = "/api/v1/auth";
    public const string ClientHeaderName = "X-WL-Client";
    public const string ExpectedClientHeaderValue = "web";
    public const string AuthenticatedPolicyName = "Authenticated";
    public const string PermissionPolicyPrefix = "Permission:";

    public const string SubjectClaim = "sub";
    public const string SessionFamilyClaim = "sid";
    public const string PermissionVersionClaim = "pv";
    public const string MustChangeCredentialsClaim = "pwd_change_required";
}
