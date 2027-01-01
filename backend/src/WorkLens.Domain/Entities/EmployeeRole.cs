using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>Assigns a role to an employee either organization-wide or limited to specific offices (decision B12).</summary>
public sealed class EmployeeRole : AuditableEntityBase
{
    public required Guid EmployeeId { get; init; }

    public Employee Employee { get; init; } = null!;

    public required Guid RoleId { get; init; }

    public Role Role { get; init; } = null!;

    public RoleAssignmentScope Scope { get; set; } = RoleAssignmentScope.Organization;

    public ICollection<EmployeeRoleOffice> Offices { get; } = [];
}
