namespace WorkLens.Application.Authentication;

/// <summary>Protects post-login redirects against open-redirect attacks by allowing only local relative paths.</summary>
public static class SafeReturnUrlValidator
{
    public const string DefaultRedirectPath = "/";

    public static string Resolve(string? returnUrl)
    {
        if (string.IsNullOrWhiteSpace(returnUrl))
        {
            return DefaultRedirectPath;
        }

        if (!returnUrl.StartsWith('/') || returnUrl.StartsWith("//", StringComparison.Ordinal) || returnUrl.StartsWith("/\\", StringComparison.Ordinal))
        {
            return DefaultRedirectPath;
        }

        return returnUrl;
    }
}
