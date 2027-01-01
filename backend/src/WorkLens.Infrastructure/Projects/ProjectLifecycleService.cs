using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Projects;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Projects;

/// <summary>Changes a project's status and keeps the history of it.</summary>
public sealed class ProjectLifecycleService(
    WorkLensDbContext dbContext,
    ProjectAccess access,
    TimeProvider timeProvider) : IProjectLifecycleService
{
    public async Task ChangeAsync(
        Guid callerId,
        Guid projectId,
        string version,
        ProjectStatusChange change,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.GetNames<ProjectStatus>().Contains(change.ToStatus, StringComparer.Ordinal))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "toStatus", [ProjectRules.FormatCode]);
        }

        var target = Enum.Parse<ProjectStatus>(change.ToStatus!);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var project = await LoadAsync(callerId, projectId, version, cancellationToken);
        var reason = ProjectStateMachine.Ensure(project.Status, target, change.Reason);
        project.StatusBeforeArchive = target == ProjectStatus.Archived ? project.Status : null;
        Move(project, target, callerId, reason);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task UnarchiveAsync(
        Guid callerId,
        Guid projectId,
        string version,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var project = await LoadAsync(callerId, projectId, version, cancellationToken);
        if (project.Status != ProjectStatus.Archived || project.StatusBeforeArchive is not { } earlier)
        {
            throw new DomainException(ErrorCodes.PrjInvalidTransition);
        }

        var isNameTaken = await dbContext.Projects.AnyAsync(
            other => other.Id != projectId && other.Name == project.Name && other.Status != ProjectStatus.Archived,
            cancellationToken);
        if (isNameTaken)
        {
            throw new DomainException(ErrorCodes.PrjNameDuplicate);
        }

        project.StatusBeforeArchive = null;
        Move(project, earlier, callerId, reason: null);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectHistoryEntry>> HistoryAsync(
        Guid callerId,
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var caller = await access.CallerAsync(callerId, cancellationToken);
        await access.FindAsync(caller, projectId, cancellationToken);
        var entries = await (
            from entry in dbContext.ProjectStatusHistory
            join person in dbContext.Employees on entry.ChangedById equals person.Id
            where entry.ProjectId == projectId
            orderby entry.ChangedUtc descending
            select new { entry.FromStatus, entry.ToStatus, person.DisplayName, entry.ChangedUtc, entry.Reason })
            .ToListAsync(cancellationToken);
        return [.. entries.Select(entry => new ProjectHistoryEntry(
            entry.FromStatus.ToString(),
            entry.ToStatus.ToString(),
            entry.DisplayName,
            DateTime.SpecifyKind(entry.ChangedUtc, DateTimeKind.Utc),
            entry.Reason))];
    }

    private async Task<Project> LoadAsync(
        Guid callerId,
        Guid projectId,
        string version,
        CancellationToken cancellationToken)
    {
        await access.LockWritesAsync(cancellationToken);
        var caller = await access.CallerAsync(callerId, cancellationToken);
        var project = await access.FindAsync(caller, projectId, cancellationToken);
        if (!caller.CanManage(project.OwnerId))
        {
            throw new DomainException(ErrorCodes.Forbidden);
        }

        var current = Convert.ToBase64String(project.RowVersion);
        return string.Equals(current, version, StringComparison.Ordinal)
            ? project
            : throw DomainException.ConcurrencyConflict(current);
    }

    private void Move(Project project, ProjectStatus target, Guid callerId, string? reason)
    {
        dbContext.ProjectStatusHistory.Add(new ProjectStatusHistory
        {
            ProjectId = project.Id,
            FromStatus = project.Status,
            ToStatus = target,
            ChangedById = callerId,
            ChangedUtc = timeProvider.GetUtcNow().UtcDateTime,
            Reason = reason,
        });
        project.Status = target;
    }
}
