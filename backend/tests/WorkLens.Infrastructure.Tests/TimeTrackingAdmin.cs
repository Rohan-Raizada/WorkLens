using Microsoft.EntityFrameworkCore;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Tests;

/// <summary>
/// The system administrator alone does not log time. Tests that log as the administrator give that
/// account the Developer role too, and take it back afterwards.
/// </summary>
internal static class TimeTrackingAdmin
{
    public static async Task StartAsync(WorkLensDbContext db, Guid adminId)
    {
        await StopAsync(db, adminId);
        var developer = await db.Roles.Where(role => role.Code == "developer").Select(role => role.Id).SingleAsync();
        db.EmployeeRoles.Add(new EmployeeRole { EmployeeId = adminId, RoleId = developer, Scope = RoleAssignmentScope.Organization });
        await db.SaveChangesAsync();
    }

    public static Task StopAsync(WorkLensDbContext db, Guid adminId) =>
        db.EmployeeRoles.Where(grant => grant.EmployeeId == adminId && grant.Role.Code == "developer").ExecuteDeleteAsync();
}
