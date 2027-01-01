namespace WorkLens.Application.Roles;

/// <summary>A role with its permissions and the version needed to change it.</summary>
public sealed record RoleDetail
{
    public required Guid Id { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }

    public required string Description { get; init; }

    public required bool IsSystem { get; init; }

    public required bool IsSingleHolder { get; init; }

    public required int EmployeeCount { get; init; }

    public required IReadOnlyList<string> PermissionCodes { get; init; }

    public required string Version { get; init; }
}
