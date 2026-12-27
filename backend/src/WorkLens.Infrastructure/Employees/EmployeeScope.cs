using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Authentication;
using WorkLens.Application.Employees;
using WorkLens.Infrastructure.Persistence;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Infrastructure.Employees;

/// <summary>Managers see themselves, everyone below them and the teams they lead.</summary>
public sealed class EmployeeScope(WorkLensDbContext dbContext, IPermissionLookup permissions) : IEmployeeScope
{
    public async Task<IReadOnlyList<Guid>?> VisibleIdsAsync(Guid callerId, CancellationToken cancellationToken = default)
    {
        var snapshot = await permissions.GetAccessSnapshotAsync(callerId, cancellationToken);
        if (snapshot is not null
            && (snapshot.Permissions.Contains(P.EmployeesManage) || snapshot.Permissions.Contains(P.ReportsViewAll)))
        {
            return null;
        }

        var visible = await ReportTreeAsync(callerId, cancellationToken);
        var members = await dbContext.Employees
            .Where(employee => dbContext.Teams.Any(team => team.Id == employee.TeamId && team.LeadId == callerId))
            .Select(employee => employee.Id)
            .ToListAsync(cancellationToken);
        visible.UnionWith(members);
        return [.. visible];
    }

    public async Task<IReadOnlyList<Guid>> ApprovableIdsAsync(Guid callerId, CancellationToken cancellationToken = default)
    {
        var people = await ReportTreeAsync(callerId, cancellationToken);
        var snapshot = await permissions.GetAccessSnapshotAsync(callerId, cancellationToken);
        if (snapshot is not null && snapshot.Permissions.Contains(P.EmployeesManage))
        {
            people.UnionWith(await IsSystemAdministratorAsync(callerId, cancellationToken)
                ? await dbContext.Employees.Select(employee => employee.Id).ToListAsync(cancellationToken)
                : await WithoutApproverAsync(cancellationToken));
        }

        return [.. people.Where(id => id != callerId)];
    }

    private Task<bool> IsSystemAdministratorAsync(Guid employeeId, CancellationToken cancellationToken) =>
        dbContext.EmployeeRoles.AnyAsync(grant => grant.EmployeeId == employeeId && grant.Role.IsSystemProtected, cancellationToken);

    /// <summary>People for whom nobody up the reporting line is an active employee who may approve.</summary>
    private async Task<List<Guid>> WithoutApproverAsync(CancellationToken cancellationToken)
    {
        var approvers = (await (
            from grant in dbContext.EmployeeRoles
            join link in dbContext.RolePermissions on grant.RoleId equals link.RoleId
            join permission in dbContext.Permissions on link.PermissionId equals permission.Id
            where permission.Code == P.LeavesApprove && grant.Employee.IsActive
            select grant.EmployeeId).ToListAsync(cancellationToken)).ToHashSet();
        var managers = await dbContext.EmployeeManagerAssignments.AsNoTracking()
            .Where(line => line.EffectiveTo == null)
            .ToDictionaryAsync(line => line.EmployeeId, line => line.ManagerId, cancellationToken);
        var employees = await dbContext.Employees.Select(employee => employee.Id).ToListAsync(cancellationToken);
        return [.. employees.Where(id => !HasApproverAbove(id, managers, approvers))];
    }

    private static bool HasApproverAbove(Guid employeeId, Dictionary<Guid, Guid> managers, HashSet<Guid> approvers)
    {
        var seen = new HashSet<Guid> { employeeId };
        var current = employeeId;
        while (managers.TryGetValue(current, out current) && seen.Add(current))
        {
            if (approvers.Contains(current))
            {
                return true;
            }
        }

        return false;
    }

    private async Task<HashSet<Guid>> ReportTreeAsync(Guid callerId, CancellationToken cancellationToken)
    {
        var lines = await dbContext.EmployeeManagerAssignments.AsNoTracking()
            .Where(line => line.EffectiveTo == null)
            .Select(line => new { line.ManagerId, line.EmployeeId })
            .ToListAsync(cancellationToken);
        var reports = lines.ToLookup(line => line.ManagerId, line => line.EmployeeId);
        var found = new HashSet<Guid> { callerId };
        var pending = new Queue<Guid>(found);
        while (pending.TryDequeue(out var managerId))
        {
            foreach (var report in reports[managerId].Where(found.Add))
            {
                pending.Enqueue(report);
            }
        }

        return found;
    }
}
