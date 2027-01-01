using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Projects;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;
using WorkLens.Shared.Paging;

namespace WorkLens.Infrastructure.Projects;

/// <summary>Lists, creates and edits projects within the caller's reach.</summary>
public sealed class ProjectService(
    WorkLensDbContext dbContext,
    ProjectAccess access,
    TimeProvider timeProvider) : IProjectService
{
    public async Task<PagedResult<ProjectSummary>> ListAsync(
        Guid callerId,
        ProjectListQuery query,
        CancellationToken cancellationToken = default)
    {
        var validation = new PageRequest { Page = query.Page, PageSize = query.PageSize }.Validate();
        if (validation.IsFailure)
        {
            throw new DomainException(validation.Error.Code);
        }

        var caller = await access.CallerAsync(callerId, cancellationToken);
        var visible = access.Visible(caller);
        if (!query.ShowArchived)
        {
            visible = visible.Where(project => project.Status != ProjectStatus.Archived);
        }

        var projects = Search(visible, query.Q);
        var total = await projects.CountAsync(cancellationToken);
        var page = projects.OrderBy(project => project.Name)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize);
        var items = await SummariesAsync(page, cancellationToken);
        return new PagedResult<ProjectSummary> { Items = items, Page = query.Page, PageSize = query.PageSize, TotalCount = total };
    }

    public async Task<ProjectDetail> GetAsync(
        Guid callerId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var caller = await access.CallerAsync(callerId, cancellationToken);
        var project = await access.FindAsync(caller, projectId, cancellationToken);
        return await DetailAsync(caller, project, cancellationToken);
    }

    public async Task<ProjectDetail> CreateAsync(
        Guid callerId,
        ProjectInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = ProjectRules.Validate(input);
        var caller = await access.CallerAsync(callerId, cancellationToken);
        var ownerId = valid.OwnerId ?? callerId;
        if (ownerId != callerId && !caller.SeesAll)
        {
            throw new DomainException(ErrorCodes.PrjOwnerNotAllowed);
        }

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        await (ownerId == callerId
            ? access.EnsureCanOwnAsync(ownerId, cancellationToken)
            : access.EnsureCanBeChosenAsync(ownerId, cancellationToken));
        await EnsureFreeAsync(valid, ownId: null, cancellationToken);
        var project = Add(valid, ownerId);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await DetailAsync(caller, project, cancellationToken);
    }

    public async Task<ProjectDetail> UpdateAsync(
        Guid callerId,
        Guid projectId,
        string version,
        ProjectInput input,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        var caller = await access.CallerAsync(callerId, cancellationToken);
        var project = await access.FindAsync(caller, projectId, cancellationToken);
        EnsureEditable(caller, project, version, input);
        var valid = ProjectRules.Validate(input with { Code = project.Code });
        EnsureAllowedByStatus(project, valid);
        await EnsureFreeAsync(valid, projectId, cancellationToken);
        Apply(project, valid);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await DetailAsync(caller, project, cancellationToken);
    }

    private static void EnsureEditable(ProjectCaller caller, Project project, string version, ProjectInput input)
    {
        if (!caller.CanManage(project.OwnerId))
        {
            throw new DomainException(ErrorCodes.Forbidden);
        }

        var current = Convert.ToBase64String(project.RowVersion);
        if (!string.Equals(current, version, StringComparison.Ordinal))
        {
            throw DomainException.ConcurrencyConflict(current);
        }

        if (input.Code is not null && !string.Equals(input.Code, project.Code, StringComparison.Ordinal))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "code", [ProjectRules.FormatCode]);
        }
    }

    /// <summary>A completed project takes a new description and nothing else.</summary>
    private static void EnsureAllowedByStatus(Project project, ProjectInput valid)
    {
        var isUnchanged = string.Equals(valid.Name, project.Name, StringComparison.Ordinal)
            && string.Equals(valid.Type, project.Type.ToString(), StringComparison.Ordinal)
            && valid.StartDate == project.StartDate
            && valid.EndDate == project.EndDate
            && valid.EstimatedHours == project.EstimatedHours;
        if (project.Status == ProjectStatus.Archived || (project.Status == ProjectStatus.Completed && !isUnchanged))
        {
            throw new DomainException(ErrorCodes.PrjReadOnly);
        }
    }

    private static IQueryable<Project> Search(IQueryable<Project> projects, string? text)
    {
        var wanted = text?.Trim();
        return string.IsNullOrEmpty(wanted)
            ? projects
            : projects.Where(project => project.Name.Contains(wanted) || project.Code.Contains(wanted));
    }

    private static void Apply(Project project, ProjectInput valid)
    {
        project.Name = valid.Name!;
        project.Type = Enum.Parse<ProjectType>(valid.Type!);
        project.Description = valid.Description;
        project.StartDate = valid.StartDate!.Value;
        project.EndDate = valid.EndDate;
        project.EstimatedHours = valid.EstimatedHours;
    }

    private Project Add(ProjectInput valid, Guid ownerId)
    {
        var project = new Project
        {
            Code = valid.Code!,
            Name = valid.Name!,
            Type = Enum.Parse<ProjectType>(valid.Type!),
            OwnerId = ownerId,
            StartDate = valid.StartDate!.Value,
        };
        Apply(project, valid);
        dbContext.Projects.Add(project);
        dbContext.ProjectMembers.Add(new ProjectMember
        {
            ProjectId = project.Id,
            EmployeeId = ownerId,
            JoinedOn = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime),
        });
        return project;
    }

    private async Task EnsureFreeAsync(ProjectInput valid, Guid? ownId, CancellationToken cancellationToken)
    {
        var others = dbContext.Projects.Where(project => project.Id != ownId);
        if (ownId is null && await others.AnyAsync(project => project.Code == valid.Code, cancellationToken))
        {
            throw new DomainException(ErrorCodes.PrjCodeDuplicate);
        }

        var isNameTaken = await others.AnyAsync(
            project => project.Name == valid.Name && project.Status != ProjectStatus.Archived, cancellationToken);
        if (isNameTaken)
        {
            throw new DomainException(ErrorCodes.PrjNameDuplicate);
        }
    }

    private async Task<IReadOnlyList<ProjectSummary>> SummariesAsync(
        IQueryable<Project> page,
        CancellationToken cancellationToken) =>
        await page.AsNoTracking()
            .Select(project => new ProjectSummary
            {
                Id = project.Id,
                Code = project.Code,
                Name = project.Name,
                Type = project.Type.ToString(),
                Status = project.Status.ToString(),
                OwnerName = dbContext.Employees
                    .Where(owner => owner.Id == project.OwnerId)
                    .Select(owner => owner.DisplayName)
                    .First(),
                MemberCount = dbContext.ProjectMembers
                    .Count(member => member.ProjectId == project.Id && member.LeftOn == null),
                EstimatedHours = project.EstimatedHours,
            })
            .ToListAsync(cancellationToken);

    private async Task<ProjectDetail> DetailAsync(
        ProjectCaller caller,
        Project project,
        CancellationToken cancellationToken) => new()
        {
            Id = project.Id,
            Code = project.Code,
            Name = project.Name,
            Description = project.Description,
            Type = project.Type.ToString(),
            Status = project.Status.ToString(),
            OwnerId = project.OwnerId,
            OwnerName = await dbContext.Employees
                .Where(owner => owner.Id == project.OwnerId)
                .Select(owner => owner.DisplayName)
                .FirstAsync(cancellationToken),
            StartDate = project.StartDate,
            EndDate = project.EndDate,
            EstimatedHours = project.EstimatedHours,
            CanEdit = caller.CanManage(project.OwnerId) && project.Status != ProjectStatus.Archived,
            CanManageMembers = caller.CanManageMembers(project.OwnerId) && project.Status != ProjectStatus.Archived,
            AllowedStatuses = caller.CanManage(project.OwnerId)
                ? [.. ProjectStateMachine.TargetsFrom(project.Status).Select(status => status.ToString())]
                : [],
            CanUnarchive = caller.CanManage(project.OwnerId) && project.Status == ProjectStatus.Archived,
            Version = Convert.ToBase64String(project.RowVersion),
        };
}
