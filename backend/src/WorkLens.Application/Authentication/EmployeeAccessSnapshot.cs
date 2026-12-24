namespace WorkLens.Application.Authentication;

/// <summary>Cached authorization snapshot for a single employee.</summary>
public sealed record EmployeeAccessSnapshot
{
    public required bool IsActive { get; init; }

    public required int PermissionVersion { get; init; }

    public required IReadOnlySet<string> Permissions { get; init; }
}
