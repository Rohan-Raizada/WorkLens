namespace WorkLens.Application.Authentication;

/// <summary>Outcome of login or token refresh carrying the HTTP payload plus the raw refresh token for the cookie.</summary>
public sealed record SessionTokenOutcome<TPayload>(TPayload Payload, string RefreshToken, DateTime RefreshExpiresUtc);
