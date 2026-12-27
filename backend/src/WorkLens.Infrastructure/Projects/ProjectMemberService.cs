using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Projects;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Infrastructure.Projects;

/// <summary>Adds and removes members and hands a project to a new owner.</summary>
public sealed class ProjectMemberService(
    WorkLensDbContext dbContext,
    ProjectAccess access,
    TimeProvider timeProvider) : IProjectMemberService
{
    private const int MaxMembers = 200;
    private const int MaxPerRequest = 50;

    public async Task<IReadOnlyList<ProjectMemberSummary>> ListAsync(
        Guid callerId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var caller = await access.CallerAsync(callerId, cancellationToken);
        var project = await access.FindAsync(caller, projectId, cancellationToken);
        var members = await (
            from member in dbContext.ProjectMembers
            join person in dbContext.Employees on member.EmployeeId equals person.Id
            where member.ProjectId == projectId && member.LeftOn == null
            orderby person.DisplayName
            select new
            {
                person.Id,
                person.DisplayName,
                member.JoinedOn,
                Roles = person.EmployeeRoles.Select(held => held.Role.Name).ToList(),
            })
            .ToListAsync(cancellationToken);
        return [.. members.Select(entry =>
            new ProjectMemberSummary(
                entry.Id, entry.DisplayName, entry.Id == project.OwnerId, entry.JoinedOn,
                string.Join(", ", entry.Roles.Order(StringComparer.Ordinal))))];
    }

    public async Task<IReadOnlyList<PersonOption>> PeopleAsync(CancellationToken cancellationToken = default)
    {
        var owners = dbContext.EmployeeRoles
            .Where(role => !role.Role.IsSystemProtected && role.Role.Code != "admin-hr" && role.Role.RolePermissions.Any(grant => grant.Permission.Code == P.ProjectsOwn))
            .Select(role => role.EmployeeId);
        var people = await dbContext.Employees
            .Where(person => person.IsActive
                && (!person.EmployeeRoles.Any() || person.EmployeeRoles.Any(held => !held.Role.IsSystemProtected)))
            .OrderBy(person => person.DisplayName)
            .Select(person => new { person.Id, person.DisplayName, CanOwn = owners.Contains(person.Id) })
            .ToListAsync(cancellationToken);
        return [.. people.Select(person => new PersonOption(person.Id, person.DisplayName, person.CanOwn))];
    }

    public async Task AddAsync(
        Guid callerId,
        Guid projectId,
        IReadOnlyList<Guid> employeeIds,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await LoadForChangeAsync(callerId, projectId, cancellationToken);
        var wanted = employeeIds.Distinct().ToList();
        var active = await dbContext.Employees
            .CountAsync(person => wanted.Contains(person.Id) && person.IsActive, cancellationToken);
        if (wanted.Count is 0 or > MaxPerRequest || active != wanted.Count)
        {
            throw new DomainException(ErrorCodes.PrjMemberInvalid);
        }

        var current = await CurrentMembers(projectId)
            .Select(member => member.EmployeeId)
            .ToListAsync(cancellationToken);
        var joining = wanted.Except(current).ToList();
        if (current.Count + joining.Count > MaxMembers)
        {
            throw new DomainException(ErrorCodes.PrjMemberLimit);
        }

        var today = Today();
        dbContext.ProjectMembers.AddRange(joining.Select(
            id => new ProjectMember { ProjectId = projectId, EmployeeId = id, JoinedOn = today }));
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task RemoveAsync(
        Guid callerId,
        Guid projectId,
        Guid employeeId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var project = await LoadForChangeAsync(callerId, projectId, cancellationToken);
        if (employeeId == project.OwnerId)
        {
            throw new DomainException(ErrorCodes.PrjOwnerRemoval);
        }

        var member = await CurrentMembers(projectId)
            .SingleOrDefaultAsync(entry => entry.EmployeeId == employeeId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        member.LeftOn = Today();
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task TransferAsync(
        Guid callerId,
        Guid projectId,
        Guid ownerId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var project = await LoadForChangeAsync(callerId, projectId, cancellationToken);
        if (!await CurrentMembers(projectId).AnyAsync(member => member.EmployeeId == ownerId, cancellationToken))
        {
            throw new DomainException(ErrorCodes.PrjOwnerNotAllowed);
        }

        await access.EnsureCanBeChosenAsync(ownerId, cancellationToken);
        project.OwnerId = ownerId;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private IQueryable<ProjectMember> CurrentMembers(Guid projectId) =>
        dbContext.ProjectMembers.Where(member => member.ProjectId == projectId && member.LeftOn == null);

    private DateOnly Today() => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

    private async Task<Project> LoadForChangeAsync(
        Guid callerId,
        Guid projectId,
        CancellationToken cancellationToken)
    {
        await access.LockWritesAsync(cancellationToken);
        var caller = await access.CallerAsync(callerId, cancellationToken);
        var project = await access.FindAsync(caller, projectId, cancellationToken);
        if (!caller.CanManageMembers(project.OwnerId))
        {
            throw new DomainException(ErrorCodes.Forbidden);
        }

        return project.Status == ProjectStatus.Archived
            ? throw new DomainException(ErrorCodes.PrjReadOnly)
            : project;
    }
}
