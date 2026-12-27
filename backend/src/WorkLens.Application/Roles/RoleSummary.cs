namespace WorkLens.Application.Roles;

/// <summary>One row of the roles list.</summary>
public sealed record RoleSummary
{
    public required Guid Id { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }

    public required string Description { get; init; }

    public required int PermissionCount { get; init; }

    public required int EmployeeCount { get; init; }

    public required bool IsSystem { get; init; }

    /// <summary>The person filling a one-person role; empty when it is free or open to several.</summary>
    public string? HolderName { get; init; }
}
