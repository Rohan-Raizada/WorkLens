namespace WorkLens.Application.Authentication;

/// <summary>Signed-in employee summary and effective permission codes returned to the frontend.</summary>
public sealed record AuthenticatedUserResponse
{
    public required Guid Id { get; init; }

    public required string DisplayName { get; init; }

    public required string Email { get; init; }

    public required IReadOnlyList<string> Permissions { get; init; }

    public required bool MustChangePassword { get; init; }
}
