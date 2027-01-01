namespace WorkLens.Application.Authentication;

/// <summary>Credentials submitted to sign in with email and password.</summary>
public sealed record LoginRequest(string Email, string Password);
