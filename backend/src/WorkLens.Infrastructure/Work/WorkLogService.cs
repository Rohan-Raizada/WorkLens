using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Projects;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Time logged by the caller (LOG).</summary>
public sealed class WorkLogService(WorkLensDbContext db, ProjectAccess projects, WorkingDays days, TimeProvider clock) : IWorkLogService
{
    private const int MinutesPerDay = 1440;

    public async Task<WorkLogRange> RangeAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        if (to < from || to.DayNumber - from.DayNumber > 62)
        {
            throw new DomainException(ErrorCodes.RangeTooLarge);
        }

        var logs = await db.Set<WorkLog>().AsNoTracking()
            .Where(log => log.EmployeeId == employeeId && log.WorkDate >= from && log.WorkDate <= to)
            .OrderBy(log => log.WorkDate).ThenBy(log => log.CreatedUtc).ToListAsync(cancellationToken);
        var projectNames = await db.Projects.AsNoTracking().ToDictionaryAsync(project => project.Id, project => project.Name, cancellationToken);
        var activities = await db.ActivityTypes.AsNoTracking().ToDictionaryAsync(type => type.Id, type => type.Name, cancellationToken);
        var taskIds = logs.Select(log => log.TaskId).ToList();
        var keys = await db.Set<WorkTask>().Where(task => taskIds.Contains(task.Id)).ToDictionaryAsync(task => task.Id, task => task.Key, cancellationToken);
        var expected = await days.ExpectedAsync(employeeId, from, to, cancellationToken);
        return new WorkLogRange(
            [.. logs.Select(log => new WorkLogView(log.Id, log.WorkDate, log.ProjectId, projectNames.GetValueOrDefault(log.ProjectId, string.Empty), log.TaskId,
                log.TaskId is { } task ? keys.GetValueOrDefault(task) : null, log.ActivityTypeId, activities.GetValueOrDefault(log.ActivityTypeId, string.Empty), log.Minutes, log.Note))],
            [.. expected.OrderBy(day => day.Key).Select(day => new DayTotal(day.Key, day.Value, logs.Where(log => log.WorkDate == day.Key).Sum(log => log.Minutes)))]);
    }

    public async Task SaveAsync(Guid callerId, Guid? logId, WorkLogInput input, CancellationToken cancellationToken = default)
    {
        var date = WorkRules.Required(input.WorkDate, "workDate");
        var minutes = WorkRules.Required(input.Minutes, "minutes");
        var projectId = WorkRules.Required(input.ProjectId, "projectId");
        var activityId = WorkRules.Required(input.ActivityTypeId, "activityTypeId");
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await projects.LockWritesAsync(cancellationToken);
        await projects.FindAsync(await projects.CallerAsync(callerId, cancellationToken), projectId, cancellationToken);
        await EnsureOpenAsync(callerId, date, cancellationToken);
        await EnsureFitsAsync(callerId, logId, date, minutes, cancellationToken);
        var log = logId is null ? null : await OwnAsync(callerId, logId.Value, cancellationToken);
        if (log is null)
        {
            log = new WorkLog { EmployeeId = callerId, WorkDate = date, ProjectId = projectId, ActivityTypeId = activityId, Minutes = minutes };
            db.Set<WorkLog>().Add(log);
        }
        else
        {
            await EnsureOpenAsync(callerId, log.WorkDate, cancellationToken);
        }

        log.WorkDate = date;
        log.Minutes = minutes;
        log.ProjectId = projectId;
        log.ActivityTypeId = activityId;
        log.TaskId = input.TaskId is { } taskId && await db.Set<WorkTask>().AnyAsync(task => task.Id == taskId && task.ProjectId == projectId, cancellationToken) ? taskId : null;
        log.Note = string.IsNullOrWhiteSpace(input.Note) ? null : WorkRules.Text(input.Note, "note", 1000);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid callerId, Guid logId, CancellationToken cancellationToken = default)
    {
        var log = await OwnAsync(callerId, logId, cancellationToken);
        await EnsureOpenAsync(callerId, log.WorkDate, cancellationToken);
        db.Set<WorkLog>().Remove(log);
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<WorkLog> OwnAsync(Guid callerId, Guid logId, CancellationToken cancellationToken) =>
        await db.Set<WorkLog>().SingleOrDefaultAsync(log => log.Id == logId && log.EmployeeId == callerId, cancellationToken) ?? throw WorkRules.NotFound();

    private async Task EnsureOpenAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken)
    {
        if (date > WorkRules.Today(clock))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "workDate", ["FUTURE"]);
        }

        var first = date.AddDays(-6);
        if (await db.Set<Timesheet>().AnyAsync(sheet => sheet.EmployeeId == employeeId && sheet.Status == "APPROVED" && sheet.WeekStart >= first && sheet.WeekStart <= date, cancellationToken))
        {
            throw new DomainException(ErrorCodes.TimesheetLocked);
        }
    }

    private async Task EnsureFitsAsync(Guid employeeId, Guid? logId, DateOnly date, int minutes, CancellationToken cancellationToken)
    {
        var others = await db.Set<WorkLog>().Where(log => log.EmployeeId == employeeId && log.WorkDate == date && log.Id != logId).SumAsync(log => log.Minutes, cancellationToken);
        if (minutes < 1 || others + minutes > MinutesPerDay)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "minutes", ["RANGE"]);
        }
    }
}
