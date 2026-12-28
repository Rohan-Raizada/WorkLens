using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Settings;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Projects;
using WorkLens.Shared;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Infrastructure.Work;

/// <summary>Tasks of the projects a caller can see (TSK).</summary>
public sealed class TaskService(WorkLensDbContext db, ProjectAccess projects, ISettingsService settings) : ITaskService
{
    private static readonly Dictionary<string, string[]> Moves = new(StringComparer.Ordinal)
    {
        ["TODO"] = ["IN_PROGRESS", "CANCELLED"],
        ["IN_PROGRESS"] = ["TODO", "IN_REVIEW", "COMPLETED", "CANCELLED"],
        ["BLOCKED"] = ["CANCELLED"],
        ["IN_REVIEW"] = ["IN_PROGRESS", "COMPLETED", "CANCELLED"],
        ["COMPLETED"] = ["IN_PROGRESS"],
        ["CANCELLED"] = ["TODO"],
    };

    private static readonly string[] Priorities = ["LOW", "MEDIUM", "HIGH", "CRITICAL"];

    public async Task<IReadOnlyList<TaskView>> ListAsync(Guid callerId, TaskFilter filter, CancellationToken cancellationToken = default)
    {
        var visible = await VisibleAsync(callerId, cancellationToken);
        var found = db.Set<WorkTask>().AsNoTracking().Where(task => visible.Contains(task.ProjectId));
        found = filter.ProjectId is { } project ? found.Where(task => task.ProjectId == project) : found;
        found = string.IsNullOrEmpty(filter.Status) ? found : found.Where(task => task.Status == filter.Status);
        found = filter.Mine ? found.Where(task => task.AssigneeId == callerId) : found;
        found = string.IsNullOrWhiteSpace(filter.Search) ? found : found.Where(task => task.Title.Contains(filter.Search) || task.Key.Contains(filter.Search));
        var tasks = await found.OrderByDescending(task => task.CreatedUtc).Take(500).ToListAsync(cancellationToken);
        return await ViewsAsync(tasks, withComments: false, cancellationToken);
    }

    public async Task<TaskView> GetAsync(Guid callerId, Guid taskId, CancellationToken cancellationToken = default)
    {
        var task = await FindAsync(callerId, taskId, cancellationToken);
        var view = (await ViewsAsync([task], withComments: true, cancellationToken))[0];
        var caller = await projects.CallerAsync(callerId, cancellationToken);
        view = MayMove(caller, task) ? view : view with { AllowedStatuses = [] };
        return await TaskTrail.AddAsync(db, view, cancellationToken);
    }

    public async Task<TaskView> CreateAsync(Guid callerId, TaskInput input, CancellationToken cancellationToken = default)
    {
        var projectId = WorkRules.Required(input.ProjectId, "projectId");
        var title = WorkRules.Text(input.Title, "title", 200, 3);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await projects.LockWritesAsync(cancellationToken);
        var caller = await projects.CallerAsync(callerId, cancellationToken);
        var project = await projects.FindAsync(caller, projectId, cancellationToken);
        EnsureAcceptsWork(project);
        await EnsureMayAssignAsync(caller, null, input.AssigneeId, cancellationToken);
        await EnsureAssigneeAsync(projectId, input.AssigneeId, cancellationToken);
        var number = 1 + await db.Set<WorkTask>().IgnoreQueryFilters().Where(task => task.ProjectId == projectId).CountAsync(cancellationToken);
        var task = new WorkTask { Key = $"{project.Code}-{number}", ProjectId = projectId, Number = number, Title = title, Priority = "MEDIUM", Status = "TODO" };
        Apply(task, input);
        db.Set<WorkTask>().Add(task);
        WorkRules.Notify(db, task.AssigneeId, callerId, $"You were assigned {task.Key}: {title}", $"/tasks/{task.Id}");
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await GetAsync(callerId, task.Id, cancellationToken);
    }

    public async Task<TaskView> UpdateAsync(Guid callerId, Guid taskId, TaskInput input, CancellationToken cancellationToken = default)
    {
        var task = await FindAsync(callerId, taskId, cancellationToken);
        var previous = task.AssigneeId;
        var caller = await projects.CallerAsync(callerId, cancellationToken);
        await EnsureMayAssignAsync(caller, previous, input.AssigneeId, cancellationToken);
        await EnsureAssigneeAsync(task.ProjectId, input.AssigneeId, cancellationToken);
        task.Title = WorkRules.Text(input.Title, "title", 200, 3);
        Apply(task, input);
        if (task.AssigneeId != previous)
        {
            WorkRules.Notify(db, task.AssigneeId, callerId, $"You were assigned {task.Key}: {task.Title}", $"/tasks/{task.Id}");
        }

        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(callerId, taskId, cancellationToken);
    }

    public async Task<TaskView> MoveAsync(Guid callerId, Guid taskId, TaskStatusInput input, CancellationToken cancellationToken = default)
    {
        var task = await FindAsync(callerId, taskId, cancellationToken);
        if (!MayMove(await projects.CallerAsync(callerId, cancellationToken), task))
        {
            throw new DomainException(ErrorCodes.Forbidden);
        }

        var to = input.ToStatus ?? string.Empty;
        if (!Moves[task.Status].Contains(to, StringComparer.Ordinal))
        {
            throw new DomainException(ErrorCodes.TaskInvalidTransition);
        }

        if (string.Equals(to, "IN_PROGRESS", StringComparison.Ordinal) && task.AssigneeId is null)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "assigneeId", ["REQUIRED"]);
        }

        if (to is "CANCELLED" || task.Status is "COMPLETED" or "CANCELLED")
        {
            var reason = WorkRules.Text(input.Reason, "reason", 500);
            db.Set<TaskComment>().Add(new TaskComment { TaskId = taskId, AuthorId = callerId, Text = $"{to}: {reason}" });
        }

        task.Status = to;
        WorkRules.Notify(db, task.AssigneeId, callerId, $"{task.Key} moved to {to}", $"/tasks/{task.Id}");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(callerId, taskId, cancellationToken);
    }

    public async Task<TaskView> CommentAsync(Guid callerId, Guid taskId, TextInput input, CancellationToken cancellationToken = default)
    {
        var task = await FindAsync(callerId, taskId, cancellationToken);
        db.Set<TaskComment>().Add(new TaskComment { TaskId = taskId, AuthorId = callerId, Text = WorkRules.Text(input.Text, "text", 2000) });
        WorkRules.Notify(db, task.AssigneeId, callerId, $"New comment on {task.Key}", $"/tasks/{task.Id}");
        await db.SaveChangesAsync(cancellationToken);
        return await GetAsync(callerId, taskId, cancellationToken);
    }

    public async Task<IReadOnlyList<LookupItem>> LookupAsync(string kind, Guid callerId, Guid? projectId, CancellationToken cancellationToken = default)
    {
        var visible = await VisibleAsync(callerId, cancellationToken);
        var only = string.Equals(kind, "members", StringComparison.Ordinal) ? await OnlyAssigneeAsync(callerId, cancellationToken) : null;
        var items = kind switch
        {
            "projects" => db.Projects.Where(project => visible.Contains(project.Id)).Select(project => new { project.Id, project.Name }),
            "members" => db.Employees.Where(employee => employee.IsActive && (only == null || employee.Id == only)
                    && (!employee.EmployeeRoles.Any() || employee.EmployeeRoles.Any(held => !held.Role.IsSystemProtected))
                    && db.ProjectMembers.Any(member => member.EmployeeId == employee.Id && member.ProjectId == projectId && member.LeftOn == null))
                .Select(employee => new { employee.Id, Name = employee.DisplayName }),
            "teams" => db.Teams.Where(team => team.IsActive).Select(team => new { team.Id, team.Name }),
            "people" => db.Employees.Where(employee => employee.IsActive).Select(employee => new { employee.Id, Name = employee.DisplayName }),
            "activityTypes" => db.ActivityTypes.Where(type => type.IsActive).Select(type => new { type.Id, type.Name }),
            "blockerTypes" => db.BlockerTypes.Where(type => type.IsActive).Select(type => new { type.Id, type.Name }),
            "leaveTypes" => db.LeaveTypes.Where(type => type.IsActive).Select(type => new { type.Id, type.Name }),
            "tasks" => db.Set<WorkTask>().Where(task => visible.Contains(task.ProjectId) && (projectId == null || task.ProjectId == projectId) && task.Status != "CANCELLED")
                .Select(task => new { task.Id, Name = task.Key + " " + task.Title }),
            _ => throw WorkRules.NotFound(),
        };
        return [.. (await items.ToListAsync(cancellationToken)).OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).Select(item => new LookupItem(item.Id, item.Name))];
    }

    /// <summary>Whoever manages projects leads the work; everyone else acts on their own tasks (TSK-04, TSK-05).</summary>
    private static bool Leads(ProjectCaller caller) => caller.Permissions.Contains(P.ProjectsManage);

    private static bool MayMove(ProjectCaller caller, WorkTask task) => Leads(caller) || task.AssigneeId == caller.Id;

    private async Task<bool> MaySelfAssignAsync(CancellationToken cancellationToken) =>
        string.Equals((await settings.ValuesAsync(cancellationToken))[SettingKeys.SelfAssignEnabled], SettingCatalog.On, StringComparison.Ordinal);

    /// <summary>The one person a caller who does not lead may be offered: themselves, or nobody.</summary>
    private async Task<Guid?> OnlyAssigneeAsync(Guid callerId, CancellationToken cancellationToken)
    {
        var caller = await projects.CallerAsync(callerId, cancellationToken);
        if (Leads(caller))
        {
            return null;
        }

        return await MaySelfAssignAsync(cancellationToken) ? callerId : Guid.Empty;
    }

    // Without leading, a person can only take a free task or give up their own.
    private async Task EnsureMayAssignAsync(ProjectCaller caller, Guid? previous, Guid? next, CancellationToken cancellationToken)
    {
        if (previous == next)
        {
            return;
        }

        var isOwnOnly = (previous is null || previous == caller.Id) && (next is null || next == caller.Id);
        var mayAssign = caller.Permissions.Contains(P.TasksAssign)
            && (Leads(caller) || (isOwnOnly && await MaySelfAssignAsync(cancellationToken)));
        if (!mayAssign)
        {
            throw new DomainException(ErrorCodes.Forbidden);
        }
    }

    private static void Apply(WorkTask task, TaskInput input)
    {
        var priority = string.IsNullOrEmpty(input.Priority) ? "MEDIUM" : input.Priority;
        task.Priority = Priorities.Contains(priority, StringComparer.Ordinal) ? priority : throw DomainException.ForField(ErrorCodes.ValidationFailed, "priority", ["FORMAT"]);
        task.EstimateHours = input.EstimateHours is null or (>= 0.25m and <= 1000m) ? input.EstimateHours : throw DomainException.ForField(ErrorCodes.ValidationFailed, "estimateHours", ["RANGE"]);
        task.Description = WorkRules.Optional(input.Description, "description", 5000);
        task.DueDate = input.DueDate;
        task.AssigneeId = input.AssigneeId;
    }

    private static void EnsureAcceptsWork(Project project)
    {
        if (project.Status is ProjectStatus.Completed or ProjectStatus.Archived or ProjectStatus.OnHold)
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }
    }

    private async Task EnsureAssigneeAsync(Guid projectId, Guid? assigneeId, CancellationToken cancellationToken)
    {
        if (assigneeId is { } chosen && !await db.ProjectMembers.AnyAsync(member => member.ProjectId == projectId && member.EmployeeId == chosen && member.LeftOn == null, cancellationToken))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "assigneeId", ["NOT_A_MEMBER"]);
        }
    }

    private async Task<List<Guid>> VisibleAsync(Guid callerId, CancellationToken cancellationToken)
    {
        var caller = await projects.CallerAsync(callerId, cancellationToken);
        return await projects.Visible(caller).Select(project => project.Id).ToListAsync(cancellationToken);
    }

    private async Task<WorkTask> FindAsync(Guid callerId, Guid taskId, CancellationToken cancellationToken)
    {
        var visible = await VisibleAsync(callerId, cancellationToken);
        return await db.Set<WorkTask>().SingleOrDefaultAsync(task => task.Id == taskId && visible.Contains(task.ProjectId), cancellationToken) ?? throw WorkRules.NotFound();
    }

    private async Task<IReadOnlyList<TaskView>> ViewsAsync(IReadOnlyList<WorkTask> tasks, bool withComments, CancellationToken cancellationToken)
    {
        var ids = tasks.Select(task => (Guid?)task.Id).ToList();
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        var projectNames = await db.Projects.AsNoTracking().ToDictionaryAsync(project => project.Id, project => project.Name, cancellationToken);
        var actual = await db.Set<WorkLog>().Where(log => ids.Contains(log.TaskId)).GroupBy(log => log.TaskId)
            .Select(group => new { group.Key, Minutes = group.Sum(log => log.Minutes) }).ToListAsync(cancellationToken);
        var comments = withComments
            ? await db.Set<TaskComment>().AsNoTracking().Where(comment => ids.Contains(comment.TaskId)).OrderBy(comment => comment.CreatedUtc).ToListAsync(cancellationToken)
            : [];
        return
        [
            .. tasks.Select(task => new TaskView(
                task.Id, task.Key, task.ProjectId, projectNames.GetValueOrDefault(task.ProjectId, string.Empty), task.Title, task.Description, task.Priority, task.Status,
                task.EstimateHours, Math.Round((actual.Find(entry => entry.Key == task.Id)?.Minutes ?? 0) / 60m, 2), task.DueDate, task.AssigneeId,
                task.AssigneeId is { } assignee ? names.GetValueOrDefault(assignee) : null, Moves[task.Status],
                [.. comments.Where(comment => comment.TaskId == task.Id).Select(comment => new CommentView(names.GetValueOrDefault(comment.AuthorId, string.Empty), comment.Text, comment.CreatedUtc))])),
        ];
    }
}
