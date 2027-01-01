using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Projects;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Time logged by the caller (LOG).</summary>
public sealed class WorkLogService(WorkLensDbContext db, ProjectAccess projects, WorkingDays days, WorkLogRules rules) : IWorkLogService
{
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
        var limits = await rules.CurrentAsync(cancellationToken);
        return new WorkLogRange(
            [.. logs.Select(log => new WorkLogView(log.Id, log.WorkDate, log.ProjectId, log.ProjectId is { } project ? projectNames.GetValueOrDefault(project, string.Empty) : string.Empty, log.TaskId,
                log.TaskId is { } task ? keys.GetValueOrDefault(task) : null, log.ActivityTypeId, activities.GetValueOrDefault(log.ActivityTypeId, string.Empty), log.Minutes, log.Note, log.EventId, log.HolidayReason))],
            [.. expected.OrderBy(day => day.Key).Select(day => new DayTotal(day.Key, day.Value, logs.Where(log => log.WorkDate == day.Key).Sum(log => log.Minutes)))],
            limits.LimitMinutes, limits.WarningMinutes, limits.EditableFrom);
    }

    public async Task SaveAsync(Guid callerId, Guid? logId, WorkLogInput input, CancellationToken cancellationToken = default)
    {
        var date = WorkRules.Required(input.WorkDate, "workDate");
        var minutes = WorkRules.Required(input.Minutes, "minutes");
        var projectId = WorkRules.Required(input.ProjectId, "projectId");
        var activityId = WorkRules.Required(input.ActivityTypeId, "activityTypeId");
        if (!await WorkTracking.AppliesAsync(db, callerId, cancellationToken))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "workDate", ["NOT_TRACKED"]);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await projects.LockWritesAsync(cancellationToken);
        var project = await projects.FindAsync(await projects.CallerAsync(callerId, cancellationToken), projectId, cancellationToken);
        if (project.Status is ProjectStatus.Completed or ProjectStatus.Archived)
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }

        await rules.EnsureEditableAsync(callerId, date, cancellationToken);
        await rules.EnsureFitsAsync(callerId, logId, date, minutes, cancellationToken);
        var holidayReason = await HolidayReasonAsync(callerId, date, input.HolidayReason, cancellationToken);
        var log = logId is null ? null : await OwnAsync(callerId, logId.Value, cancellationToken);
        if (log is null)
        {
            log = new WorkLog { EmployeeId = callerId, WorkDate = date, ProjectId = projectId, ActivityTypeId = activityId, Minutes = minutes };
            db.Set<WorkLog>().Add(log);
        }
        else
        {
            await rules.EnsureEditableAsync(callerId, log.WorkDate, cancellationToken);
        }

        var taskId = await TaskAsync(callerId, projectId, input.TaskId, log.TaskId, cancellationToken);
        log.WorkDate = date;
        log.Minutes = minutes;
        log.ProjectId = projectId;
        log.ActivityTypeId = activityId;
        log.TaskId = taskId;
        log.Note = string.IsNullOrWhiteSpace(input.Note) ? null : WorkRules.Text(input.Note, "note", 1000);
        log.HolidayReason = holidayReason;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid callerId, Guid logId, CancellationToken cancellationToken = default)
    {
        var log = await OwnAsync(callerId, logId, cancellationToken);
        await rules.EnsureEditableAsync(callerId, log.WorkDate, cancellationToken);
        log.MarkDeleted(callerId, DateTime.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Time goes on one's own tasks; a log keeps the task it already has, even after reassignment.</summary>
    private async Task<Guid?> TaskAsync(Guid callerId, Guid projectId, Guid? chosen, Guid? current, CancellationToken cancellationToken)
    {
        if (chosen is null)
        {
            return null;
        }

        var allowed = await db.Set<WorkTask>().AnyAsync(
            task => task.Id == chosen && task.ProjectId == projectId && (task.AssigneeId == callerId || task.Id == current),
            cancellationToken);
        return allowed ? chosen : throw DomainException.ForField(ErrorCodes.ValidationFailed, "taskId", ["NOT_ASSIGNED"]);
    }

    /// <summary>No time on a day of leave; a day off needs a reason, and only a day off takes one.</summary>
    private async Task<string?> HolidayReasonAsync(Guid employeeId, DateOnly date, string? reason, CancellationToken cancellationToken)
    {
        if (await days.IsOnLeaveAsync(employeeId, date, cancellationToken))
        {
            throw new DomainException(ErrorCodes.WorklogOnLeaveDay);
        }

        var office = await db.Employees.Where(employee => employee.Id == employeeId).Select(employee => employee.OfficeId).SingleAsync(cancellationToken);
        var isOff = (await days.OffDatesAsync(office, date, date, cancellationToken)).Contains(date);
        if (string.IsNullOrWhiteSpace(reason))
        {
            return isOff ? throw new DomainException(ErrorCodes.WorklogNonWorkingDay) : null;
        }

        return isOff ? WorkRules.Text(reason, "holidayReason", 500) : throw new DomainException(ErrorCodes.WorklogHolidayFlagInvalid);
    }

    private async Task<WorkLog> OwnAsync(Guid callerId, Guid logId, CancellationToken cancellationToken) =>
        await db.Set<WorkLog>().SingleOrDefaultAsync(log => log.Id == logId && log.EmployeeId == callerId && log.EventId == null, cancellationToken) ?? throw WorkRules.NotFound();
}
