using Microsoft.EntityFrameworkCore;
using WorkLens.Domain.Constants;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Work;

/// <summary>Leads and above take leave without balances; their manager still approves it.</summary>
public static class LeaveCounting
{
    /// <summary>
    /// The system administrator role holds every permission, so it does not take part: only a role
    /// somebody chose to mark makes a person's leave uncounted.
    /// </summary>
    public static async Task<bool> IsCountedAsync(WorkLensDbContext db, Guid employeeId, CancellationToken cancellationToken = default) =>
        !await (
            from grant in db.EmployeeRoles
            join link in db.RolePermissions on grant.RoleId equals link.RoleId
            join permission in db.Permissions on link.PermissionId equals permission.Id
            where grant.EmployeeId == employeeId && !grant.Role.IsSystemProtected && permission.Code == PermissionCatalog.LeavesUncounted
            select grant.Id).AnyAsync(cancellationToken);
}
