#pragma warning disable MA0006 // Status codes are compared ordinally, which == already does.
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Blockers hold a task until they are resolved (BLK).</summary>
public sealed class BlockerService(WorkLensDbContext db, ITaskService tasks, IEmployeeScope scope, TimeProvider clock) : IBlockerService
{
    private static readonly string[] Severities = ["LOW", "MEDIUM", "HIGH", "CRITICAL"];

    public async Task<IReadOnlyList<BlockerView>> ListAsync(Guid callerId, string? status, CancellationToken cancellationToken = default)
    {
        var visible = await scope.VisibleIdsAsync(callerId, cancellationToken);
        var found = db.Set<Blocker>().AsNoTracking();
        found = visible is null ? found : found.Where(blocker => visible.Contains(blocker.RaisedById) || blocker.OwnerId == callerId);
        found = string.IsNullOrEmpty(status) ? found : found.Where(blocker => blocker.Status == status);
        var blockers = await found.OrderByDescending(blocker => blocker.CreatedUtc).Take(500).ToListAsync(cancellationToken);
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        var types = await db.BlockerTypes.AsNoTracking().ToDictionaryAsync(type => type.Id, type => type.Name, cancellationToken);
        var taskIds = blockers.Select(blocker => blocker.TaskId).ToList();
        var keys = await db.Set<WorkTask>().Where(task => taskIds.Contains(task.Id)).ToDictionaryAsync(task => task.Id, task => task.Key, cancellationToken);
        return
        [
            .. blockers.Select(blocker => new BlockerView(
                blocker.Id, blocker.TaskId, keys.GetValueOrDefault(blocker.TaskId, string.Empty), types.GetValueOrDefault(blocker.BlockerTypeId, string.Empty), blocker.Description,
                names.GetValueOrDefault(blocker.RaisedById, string.Empty), blocker.OwnerId, blocker.OwnerId is { } owner ? names.GetValueOrDefault(owner) : null,
                blocker.Status, blocker.Resolution, blocker.CreatedUtc, blocker.ResolvedUtc, blocker.Severity,
                Math.Max(0, (int)((blocker.ResolvedUtc ?? clock.GetUtcNow().UtcDateTime) - blocker.CreatedUtc).TotalDays), blocker.EscalatedUtc != null)),
        ];
    }

    public async Task RaiseAsync(Guid callerId, BlockerInput input, CancellationToken cancellationToken = default)
    {
        var taskId = WorkRules.Required(input.TaskId, "taskId");
        var typeId = WorkRules.Required(input.BlockerTypeId, "blockerTypeId");
        var description = WorkRules.Text(input.Description, "description", 2000, 3);
        var severity = string.IsNullOrEmpty(input.Severity) ? "MEDIUM" : input.Severity;
        if (!Severities.Contains(severity, StringComparer.Ordinal))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "severity", ["FORMAT"]);
        }

        await tasks.GetAsync(callerId, taskId, cancellationToken);
        var task = await db.Set<WorkTask>().SingleAsync(entry => entry.Id == taskId, cancellationToken);
        if (task.Status is "COMPLETED" or "CANCELLED")
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }

        if (task.Status != "BLOCKED")
        {
            task.StatusBeforeBlock = task.Status;
            task.Status = "BLOCKED";
        }

        db.Set<Blocker>().Add(new Blocker { TaskId = taskId, BlockerTypeId = typeId, Description = description, RaisedById = callerId, OwnerId = input.OwnerId, Status = "OPEN", Severity = severity });
        var manager = await db.EmployeeManagerAssignments.Where(line => line.EmployeeId == callerId && line.EffectiveTo == null).Select(line => (Guid?)line.ManagerId).FirstOrDefaultAsync(cancellationToken);
        WorkRules.Notify(db, input.OwnerId ?? manager, callerId, $"Blocker raised on {task.Key}", "/blockers");
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task ResolveAsync(Guid callerId, Guid blockerId, TextInput input, CancellationToken cancellationToken = default)
    {
        var resolution = WorkRules.Text(input.Text, "text", 2000, 3);
        var mine = await ListAsync(callerId, "OPEN", cancellationToken);
        if (!mine.Any(entry => entry.Id == blockerId))
        {
            throw WorkRules.NotFound();
        }

        var blocker = await db.Set<Blocker>().SingleAsync(entry => entry.Id == blockerId, cancellationToken);
        blocker.Status = "RESOLVED";
        blocker.Resolution = resolution;
        blocker.ResolvedUtc = clock.GetUtcNow().UtcDateTime;
        var task = await db.Set<WorkTask>().SingleAsync(entry => entry.Id == blocker.TaskId, cancellationToken);
        var others = await db.Set<Blocker>().AnyAsync(entry => entry.TaskId == task.Id && entry.Id != blockerId && entry.Status == "OPEN", cancellationToken);
        if (!others && task.Status == "BLOCKED")
        {
            task.Status = task.StatusBeforeBlock ?? "TODO";
        }

        WorkRules.Notify(db, blocker.RaisedById, callerId, $"Blocker on {task.Key} was resolved", "/blockers");
        await db.SaveChangesAsync(cancellationToken);
    }
}
