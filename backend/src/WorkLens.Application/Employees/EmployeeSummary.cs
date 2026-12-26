namespace WorkLens.Application.Employees;

/// <summary>One row of the employee list.</summary>
public sealed record EmployeeSummary
{
    public required Guid Id { get; init; }

    public required string EmployeeCode { get; init; }

    public required string DisplayName { get; init; }

    public required string Email { get; init; }

    public required IReadOnlyList<string> Roles { get; init; }

    public required bool IsActive { get; init; }

    public string? TeamName { get; init; }

    public string? ManagerName { get; init; }

    public bool PasswordChangePending { get; init; }
}
