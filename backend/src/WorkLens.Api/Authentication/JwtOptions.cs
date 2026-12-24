namespace WorkLens.Api.Authentication;

/// <summary>JWT signing and validation configuration loaded from Auth:Jwt (SigningKey comes from secrets).</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Auth:Jwt";

    public string Issuer { get; set; } = "WorkLens";

    public string Audience { get; set; } = "WorkLens.Web";

    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 15;
}
