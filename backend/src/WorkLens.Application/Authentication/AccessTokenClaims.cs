namespace WorkLens.Application.Authentication;

/// <summary>Claims placed inside a short-lived WorkLens JWT access token.</summary>
public sealed record AccessTokenClaims
{
    public required Guid EmployeeId { get; init; }

    public required Guid SessionFamilyId { get; init; }

    public required int PermissionVersion { get; init; }

    public required bool MustChangePassword { get; init; }
}
