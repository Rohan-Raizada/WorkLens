using Microsoft.EntityFrameworkCore;
using WorkLens.Domain.Constants;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Work;

/// <summary>
/// System administrators run the application and do not track their own time. A person tracks work when
/// a role other than System Administrator lets them log it; someone with no role yet does too. That role
/// keeps the permissions, so that it can still give them to others.
/// </summary>
public static class WorkTracking
{
    public static async Task<bool> AppliesAsync(WorkLensDbContext db, Guid employeeId, CancellationToken cancellationToken = default)
    {
        var roles = await db.EmployeeRoles.Where(grant => grant.EmployeeId == employeeId)
            .Select(grant => !grant.Role.IsSystemProtected && db.RolePermissions.Any(link => link.RoleId == grant.RoleId
                && db.Permissions.Any(permission => permission.Id == link.PermissionId && permission.Code == PermissionCatalog.WorkLogsCreate)))
            .ToListAsync(cancellationToken);
        return roles.Count == 0 || roles.Contains(true);
    }
}
