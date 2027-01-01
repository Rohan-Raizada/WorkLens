namespace WorkLens.Application.Authentication;

/// <summary>API response returned after login (refresh token travels only in an HttpOnly cookie).</summary>
public sealed record LoginResponse
{
    public required string AccessToken { get; init; }

    public required int ExpiresIn { get; init; }

    public required AuthenticatedUserResponse User { get; init; }
}
