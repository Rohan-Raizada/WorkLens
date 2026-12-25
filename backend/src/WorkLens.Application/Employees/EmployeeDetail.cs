namespace WorkLens.Application.Employees;

/// <summary>One employee with the version needed to change them.</summary>
public sealed record EmployeeDetail
{
    public required Guid Id { get; init; }

    public required string EmployeeCode { get; init; }

    public required string DisplayName { get; init; }

    public required string Email { get; init; }

    public required DateOnly JoiningDate { get; init; }

    public required bool IsActive { get; init; }

    public required IReadOnlyList<string> Roles { get; init; }

    public required IReadOnlyList<Guid> RoleIds { get; init; }

    public Guid? OfficeId { get; init; }

    public Guid? ManagerId { get; init; }

    public required string Version { get; init; }
}
