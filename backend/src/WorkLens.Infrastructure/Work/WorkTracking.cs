using Microsoft.EntityFrameworkCore;
using WorkLens.Domain.Constants;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Work;

/// <summary>
/// HR and system administrators run the application and do not track their own time. A person tracks
/// work when a role other than System Administrator or Admin/HR lets them log it; someone with no role
/// yet does too. Those two keep the permissions, so that they can still give them to others.
/// </summary>
public static class WorkTracking
{
    public static async Task<bool> AppliesAsync(WorkLensDbContext db, Guid employeeId, CancellationToken cancellationToken = default)
    {
        var roles = await db.EmployeeRoles.Where(grant => grant.EmployeeId == employeeId)
            .Select(grant => !grant.Role.IsSystemProtected && grant.Role.Code != "admin-hr" && db.RolePermissions.Any(link => link.RoleId == grant.RoleId
                && db.Permissions.Any(permission => permission.Id == link.PermissionId && permission.Code == PermissionCatalog.WorkLogsCreate)))
            .ToListAsync(cancellationToken);
        return roles.Count == 0 || roles.Contains(true);
    }
}
