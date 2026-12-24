namespace WorkLens.Application.Authentication;

/// <summary>API response returned after rotating a refresh token cookie.</summary>
public sealed record RefreshResponse
{
    public required string AccessToken { get; init; }

    public required int ExpiresIn { get; init; }
}
