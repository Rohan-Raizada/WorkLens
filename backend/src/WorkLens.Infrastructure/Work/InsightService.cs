#pragma warning disable MA0006 // Status codes are compared ordinally, which == already does.
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Projects;

namespace WorkLens.Infrastructure.Work;

/// <summary>Dashboard lists (DSH-01, 02) and project progress (PRJ-05).</summary>
public sealed class InsightService(WorkLensDbContext db, IEmployeeScope scope, ProjectAccess projects, WorkingDays days, TimeProvider clock) : IInsightService
{
    public async Task<DashboardDetails> DashboardAsync(Guid callerId, CancellationToken cancellationToken = default)
    {
        var today = WorkRules.Today(clock);
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var tasks = await db.Set<WorkTask>().AsNoTracking()
            .Where(task => task.AssigneeId == callerId && task.Status != "COMPLETED" && task.Status != "CANCELLED")
            .OrderBy(task => task.DueDate == null).ThenBy(task => task.DueDate).Take(10).ToListAsync(cancellationToken);
        var mine = await WeekAsync(callerId, monday.AddDays(-7), today, cancellationToken);
        var visible = await scope.VisibleIdsAsync(callerId, cancellationToken)
            ?? await db.Employees.Select(employee => employee.Id).ToListAsync(cancellationToken);
        var members = await db.Employees.AsNoTracking().Where(person => visible.Contains(person.Id) && person.Id != callerId && person.IsActive)
            .OrderBy(person => person.DisplayName).Take(50).Select(person => new { person.Id, person.DisplayName }).ToListAsync(cancellationToken);
        var team = new List<TeamMemberDay>();
        foreach (var person in members)
        {
            if (!await WorkTracking.AppliesAsync(db, person.Id, cancellationToken))
            {
                continue;
            }

            var week = await WeekAsync(person.Id, monday, today, cancellationToken);
            var open = await db.Set<WorkTask>().CountAsync(task => task.AssigneeId == person.Id && task.Status != "COMPLETED" && task.Status != "CANCELLED", cancellationToken);
            var blockers = await db.Set<Blocker>().CountAsync(blocker => blocker.RaisedById == person.Id && blocker.Status == "OPEN", cancellationToken);
            team.Add(new TeamMemberDay(person.Id, person.DisplayName, week.Logged, week.Expected, open, blockers, week.Missing.Count));
        }

        return new DashboardDetails(
            [.. tasks.Select(task => new DueTask(task.Id, task.Key, task.Title, task.Status, task.DueDate, task.DueDate < today))],
            await WorkTracking.AppliesAsync(db, callerId, cancellationToken) ? mine.Missing : [],
            team);
    }

    public async Task<ProjectProgress> ProjectAsync(Guid callerId, Guid projectId, CancellationToken cancellationToken = default)
    {
        await projects.FindAsync(await projects.CallerAsync(callerId, cancellationToken), projectId, cancellationToken);
        var tasks = await db.Set<WorkTask>().AsNoTracking().Where(task => task.ProjectId == projectId && task.Status != "CANCELLED").ToListAsync(cancellationToken);
        var minutes = await db.Set<WorkLog>().Where(log => log.ProjectId == projectId).SumAsync(log => log.Minutes, cancellationToken);
        var completed = tasks.Count(task => task.Status == "COMPLETED");
        return new ProjectProgress(
            tasks.Count, completed, tasks.Count(task => task.Status == "BLOCKED"), tasks.Sum(task => task.EstimateHours ?? 0),
            Math.Round(minutes / 60m, 2), tasks.Count == 0 ? 0 : completed * 100 / tasks.Count);
    }

    // Today is not yet missing: there is still time to log it.
    private async Task<(int Logged, int Expected, List<DateOnly> Missing)> WeekAsync(Guid employeeId, DateOnly from, DateOnly today, CancellationToken cancellationToken)
    {
        var expected = await days.ExpectedAsync(employeeId, from, today, cancellationToken);
        var logged = await db.Set<WorkLog>().Where(log => log.EmployeeId == employeeId && log.WorkDate >= from && log.WorkDate <= today)
            .GroupBy(log => log.WorkDate).Select(group => new { group.Key, Minutes = group.Sum(log => log.Minutes) }).ToDictionaryAsync(row => row.Key, row => row.Minutes, cancellationToken);
        var missing = expected.Where(day => day.Value > 0 && day.Key < today && !logged.ContainsKey(day.Key)).Select(day => day.Key).Order().ToList();
        return (logged.Values.Sum(), expected.Values.Sum(), missing);
    }
}
