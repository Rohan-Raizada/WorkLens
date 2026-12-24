namespace WorkLens.Application.Authentication;

/// <summary>Generates signed JWT access tokens containing identity and session metadata (never permissions lists).</summary>
public interface IAccessTokenGenerator
{
    int AccessTokenLifetimeSeconds { get; }

    string GenerateAccessToken(AccessTokenClaims claims);
}
