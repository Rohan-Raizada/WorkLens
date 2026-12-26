using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>An employee account created by Admin/HR with a temporary password (decision B1).</summary>
public sealed class Employee : AuditableEntityBase
{
    public required string EmployeeCode { get; set; }

    public required string Email { get; set; }

    public required string DisplayName { get; set; }

    public string? PreferredName { get; set; }

    public string? Phone { get; set; }

    public Guid? OfficeId { get; set; }

    public Office? Office { get; set; }

    /// <summary>The one team the employee belongs to.</summary>
    public Guid? TeamId { get; set; }

    public required string PasswordHash { get; set; }

    public bool MustChangePassword { get; set; } = true;

    public bool IsActive { get; set; } = true;

    public int FailedLoginCount { get; set; }

    public DateTime? LockedOutUntilUtc { get; set; }

    public int PermissionVersion { get; set; } = 1;

    public required DateOnly JoinDate { get; set; }

    public DateOnly? LastWorkingDate { get; set; }

    public ICollection<EmployeeRole> EmployeeRoles { get; } = [];
}
