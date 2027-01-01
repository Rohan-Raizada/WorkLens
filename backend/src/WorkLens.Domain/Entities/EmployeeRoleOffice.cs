namespace WorkLens.Domain.Entities;

/// <summary>Limits a specific-office role assignment to one authorized office.</summary>
public sealed class EmployeeRoleOffice
{
    public required Guid EmployeeRoleId { get; init; }

    public EmployeeRole EmployeeRole { get; init; } = null!;

    public required Guid OfficeId { get; init; }

    public Office Office { get; init; } = null!;
}
