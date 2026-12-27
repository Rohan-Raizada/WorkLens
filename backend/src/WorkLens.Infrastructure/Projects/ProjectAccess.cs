using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Authentication;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Infrastructure.Projects;

/// <summary>Which projects a caller sees, and who may own one.</summary>
public sealed class ProjectAccess(WorkLensDbContext dbContext, IPermissionLookup permissions, AccountAccess writes)
{
    public Task LockWritesAsync(CancellationToken cancellationToken) => writes.LockWritesAsync(cancellationToken);

    public async Task<ProjectCaller> CallerAsync(Guid callerId, CancellationToken cancellationToken)
    {
        var snapshot = await permissions.GetAccessSnapshotAsync(callerId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.Unauthorized);
        return new ProjectCaller(callerId, snapshot.Permissions);
    }

    /// <summary>The caller's own projects and those of the people who report to them.</summary>
    public IQueryable<Project> Visible(ProjectCaller caller)
    {
        if (caller.SeesAll)
        {
            return dbContext.Projects;
        }

        var team = dbContext.EmployeeManagerAssignments
            .Where(line => line.ManagerId == caller.Id && line.EffectiveTo == null)
            .Select(line => line.EmployeeId);
        return dbContext.Projects.Where(project => project.OwnerId == caller.Id
            || dbContext.ProjectMembers.Any(member => member.ProjectId == project.Id
                && member.LeftOn == null
                && (member.EmployeeId == caller.Id || team.Contains(member.EmployeeId))));
    }

    /// <summary>A project the caller cannot see is reported as not found.</summary>
    public async Task<Project> FindAsync(
        ProjectCaller caller,
        Guid projectId,
        CancellationToken cancellationToken) =>
        await Visible(caller).SingleOrDefaultAsync(project => project.Id == projectId, cancellationToken)
        ?? throw new DomainException(ErrorCodes.ResourceNotFound);

    /// <summary>Who can be picked as an owner: a manager's role. HR and the administrator hold the permission only to grant it.</summary>
    public Task<bool> MayBeChosenAsync(Guid employeeId, CancellationToken cancellationToken) =>
        dbContext.EmployeeRoles.AnyAsync(grant => grant.EmployeeId == employeeId && !grant.Role.IsSystemProtected && grant.Role.Code != "admin-hr"
            && grant.Role.RolePermissions.Any(link => link.Permission.Code == P.ProjectsOwn), cancellationToken);

    public async Task EnsureCanBeChosenAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        await EnsureCanOwnAsync(employeeId, cancellationToken);
        var snapshot = await permissions.GetAccessSnapshotAsync(employeeId, cancellationToken);
        var roles = await dbContext.EmployeeRoles.Where(grant => grant.EmployeeId == employeeId)
            .Select(grant => grant.Role.IsSystemProtected || grant.Role.Code == "admin-hr")
            .ToListAsync(cancellationToken);
        var onlyRunsTheApplication = roles.Count > 0 && roles.TrueForAll(runs => runs);
        if (snapshot?.Permissions.Contains(P.ProjectsOwn) != true || onlyRunsTheApplication)
        {
            throw new DomainException(ErrorCodes.PrjOwnerNotAllowed);
        }
    }

    public async Task EnsureCanOwnAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var isActive = await dbContext.Employees
            .AnyAsync(employee => employee.Id == employeeId && employee.IsActive, cancellationToken);
        var snapshot = isActive ? await permissions.GetAccessSnapshotAsync(employeeId, cancellationToken) : null;
        if (snapshot?.Permissions.Contains(P.ProjectsManage) != true)
        {
            throw new DomainException(ErrorCodes.PrjOwnerNotAllowed);
        }
    }
}
