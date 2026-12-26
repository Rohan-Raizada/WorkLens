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
