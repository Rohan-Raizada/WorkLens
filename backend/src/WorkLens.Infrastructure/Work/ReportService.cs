using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Authentication;
using WorkLens.Application.Employees;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Infrastructure.Work;

/// <summary>Tabular reports, limited to the people the caller may report on (RPT).</summary>
public sealed class ReportService(WorkLensDbContext db, IEmployeeScope scope, IPermissionLookup permissions, WorkingDays days) : IReportService
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public async Task<ReportTable> RunAsync(Guid callerId, string kind, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        if (to < from || to.DayNumber - from.DayNumber > 366)
        {
            throw new DomainException(ErrorCodes.RangeTooLarge);
        }

        var people = await PeopleAsync(callerId, cancellationToken);
        return kind switch
        {
            "time" => await TimeAsync(people, from, to, cancellationToken),
            "projects" => await ProjectsAsync(people, from, to, cancellationToken),
            "tasks" => await TasksAsync(people, cancellationToken),
            "blockers" => await BlockersAsync(people, cancellationToken),
            "leave" => await LeaveAsync(people, from, to, cancellationToken),
            "utilisation" => await UtilisationAsync(people, from, to, cancellationToken),
            "weekly" => await WeeklyAsync(people, from, to, cancellationToken),
            "participation" => await ParticipationAsync(callerId, from, to, cancellationToken),
            _ => throw WorkRules.NotFound(),
        };
    }

    // One row per person and week that has logged time (RPT-01).
    private async Task<ReportTable> WeeklyAsync(Dictionary<Guid, string> people, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var logs = await LogsAsync(people, from, to, cancellationToken);
        var rows = logs.GroupBy(log => (log.EmployeeId, Week: log.WorkDate.AddDays(-(((int)log.WorkDate.DayOfWeek + 6) % 7))))
            .OrderBy(group => group.Key.Week).ThenBy(group => people[group.Key.EmployeeId], StringComparer.OrdinalIgnoreCase);
        return new ReportTable(
            ["Week starting", "Employee", "Days logged", "Tasks worked on", "Hours"],
            [.. rows.Select(group => (IReadOnlyList<string>)[
                Date(group.Key.Week), people[group.Key.EmployeeId], group.Select(log => log.WorkDate).Distinct().Count().ToString(Invariant),
                group.Where(log => log.TaskId != null).Select(log => log.TaskId).Distinct().Count().ToString(Invariant), Hours(group.Sum(log => log.Minutes))])]);
    }

    // Every registration of an event in the range, attended or not (RPT-06); for people who see everyone.
    private async Task<ReportTable> ParticipationAsync(Guid callerId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var snapshot = await permissions.GetAccessSnapshotAsync(callerId, cancellationToken);
        if (snapshot?.Permissions.Contains(P.ReportsViewAll) != true)
        {
            throw new DomainException(ErrorCodes.Forbidden);
        }

        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var events = await db.Set<CompanyEvent>().AsNoTracking().Where(entry => entry.Status != "CANCELLED" && entry.StartsAt >= start && entry.StartsAt < end)
            .ToDictionaryAsync(entry => entry.Id, cancellationToken);
        var ids = events.Keys.ToList();
        var seats = await db.Set<EventRegistration>().AsNoTracking().Where(seat => ids.Contains(seat.EventId)).ToListAsync(cancellationToken);
        var logs = await db.Set<WorkLog>().AsNoTracking().Where(log => log.EventId != null && ids.Contains(log.EventId.Value)).ToListAsync(cancellationToken);
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        return new ReportTable(
            ["Event", "Date", "Employee", "Attended", "Hours"],
            [.. seats.OrderBy(seat => events[seat.EventId].StartsAt).ThenBy(seat => names.GetValueOrDefault(seat.EmployeeId), StringComparer.OrdinalIgnoreCase)
                .Select(seat => (IReadOnlyList<string>)[
                    events[seat.EventId].Title, Date(DateOnly.FromDateTime(events[seat.EventId].StartsAt)), names.GetValueOrDefault(seat.EmployeeId, string.Empty),
                    seat.Attended ? "Yes" : "No", Hours(logs.Where(log => log.EventId == seat.EventId && log.EmployeeId == seat.EmployeeId).Sum(log => log.Minutes))])]);
    }

    private static string Hours(int minutes) => (minutes / 60m).ToString("0.##", Invariant);

    // Time without a project comes from company events.
    private static string ProjectName(Dictionary<Guid, string> names, Guid? projectId) =>
        projectId is { } id ? names.GetValueOrDefault(id, string.Empty) : "Company events";

    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", Invariant);

    private async Task<Dictionary<Guid, string>> PeopleAsync(Guid callerId, CancellationToken cancellationToken)
    {
        var snapshot = await permissions.GetAccessSnapshotAsync(callerId, cancellationToken) ?? throw new DomainException(ErrorCodes.Unauthorized);
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        if (snapshot.Permissions.Contains(P.ReportsViewAll))
        {
            return names;
        }

        var visible = snapshot.Permissions.Contains(P.ReportsViewTeam)
            ? await scope.VisibleIdsAsync(callerId, cancellationToken)
            : [callerId];
        return names.Where(entry => visible is null || visible.Contains(entry.Key)).ToDictionary();
    }

    private async Task<List<WorkLog>> LogsAsync(Dictionary<Guid, string> people, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var ids = people.Keys.ToList();
        return await db.Set<WorkLog>().AsNoTracking().Where(log => ids.Contains(log.EmployeeId) && log.WorkDate >= from && log.WorkDate <= to).ToListAsync(cancellationToken);
    }

    private async Task<ReportTable> TimeAsync(Dictionary<Guid, string> people, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var logs = await LogsAsync(people, from, to, cancellationToken);
        var projects = await db.Projects.AsNoTracking().ToDictionaryAsync(project => project.Id, project => project.Name, cancellationToken);
        var activities = await db.ActivityTypes.AsNoTracking().ToDictionaryAsync(type => type.Id, type => type.Name, cancellationToken);
        return new ReportTable(
            ["Date", "Employee", "Project", "Activity", "Hours", "Note"],
            [.. logs.OrderBy(log => log.WorkDate).Select(log => (IReadOnlyList<string>)[Date(log.WorkDate), people[log.EmployeeId], ProjectName(projects, log.ProjectId), activities.GetValueOrDefault(log.ActivityTypeId, string.Empty), Hours(log.Minutes), log.Note ?? string.Empty])]);
    }

    private async Task<ReportTable> ProjectsAsync(Dictionary<Guid, string> people, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var logs = await LogsAsync(people, from, to, cancellationToken);
        var projects = await db.Projects.AsNoTracking().ToDictionaryAsync(project => project.Id, project => project.Name, cancellationToken);
        return new ReportTable(
            ["Project", "People", "Hours"],
            [.. logs.GroupBy(log => log.ProjectId).Select(group => (IReadOnlyList<string>)[ProjectName(projects, group.Key), group.Select(log => log.EmployeeId).Distinct().Count().ToString(Invariant), Hours(group.Sum(log => log.Minutes))])]);
    }

    private async Task<ReportTable> TasksAsync(Dictionary<Guid, string> people, CancellationToken cancellationToken)
    {
        var ids = people.Keys.Select(id => (Guid?)id).ToList();
        var tasks = await db.Set<WorkTask>().AsNoTracking().Where(task => ids.Contains(task.AssigneeId)).OrderBy(task => task.Key).ToListAsync(cancellationToken);
        return new ReportTable(
            ["Key", "Title", "Assignee", "Status", "Priority", "Estimate", "Due"],
            [.. tasks.Select(task => (IReadOnlyList<string>)[task.Key, task.Title, people[task.AssigneeId!.Value], task.Status, task.Priority, task.EstimateHours?.ToString("0.##", Invariant) ?? string.Empty, task.DueDate is { } due ? Date(due) : string.Empty])]);
    }

    private async Task<ReportTable> BlockersAsync(Dictionary<Guid, string> people, CancellationToken cancellationToken)
    {
        var ids = people.Keys.ToList();
        var blockers = await db.Set<Blocker>().AsNoTracking().Where(blocker => ids.Contains(blocker.RaisedById)).OrderByDescending(blocker => blocker.CreatedUtc).ToListAsync(cancellationToken);
        return new ReportTable(
            ["Raised", "Raised by", "Description", "Status", "Resolution"],
            [.. blockers.Select(blocker => (IReadOnlyList<string>)[blocker.CreatedUtc.ToString("yyyy-MM-dd", Invariant), people[blocker.RaisedById], blocker.Description, blocker.Status, blocker.Resolution ?? string.Empty])]);
    }

    private async Task<ReportTable> LeaveAsync(Dictionary<Guid, string> people, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var ids = people.Keys.ToList();
        var leave = await db.Set<LeaveRequest>().AsNoTracking().Where(entry => ids.Contains(entry.EmployeeId) && entry.FromDate <= to && entry.ToDate >= from).OrderBy(entry => entry.FromDate).ToListAsync(cancellationToken);
        var types = await db.LeaveTypes.AsNoTracking().ToDictionaryAsync(type => type.Id, type => type.Name, cancellationToken);
        return new ReportTable(
            ["Employee", "Type", "From", "To", "Days", "Status"],
            [.. leave.Select(entry => (IReadOnlyList<string>)[people[entry.EmployeeId], types.GetValueOrDefault(entry.LeaveTypeId, string.Empty), Date(entry.FromDate), Date(entry.ToDate), entry.Days.ToString("0.#", Invariant), entry.Status])]);
    }

    private async Task<ReportTable> UtilisationAsync(Dictionary<Guid, string> people, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var logs = await LogsAsync(people, from, to, cancellationToken);
        var rows = new List<IReadOnlyList<string>>();
        foreach (var (id, name) in people.OrderBy(entry => entry.Value, StringComparer.OrdinalIgnoreCase).Take(500))
        {
            var expected = (await days.ExpectedAsync(id, from, to, cancellationToken)).Values.Sum();
            var logged = logs.Where(log => log.EmployeeId == id).Sum(log => log.Minutes);
            rows.Add([name, Hours(expected), Hours(logged), expected == 0 ? string.Empty : (logged * 100 / expected).ToString(Invariant) + "%"]);
        }

        return new ReportTable(["Employee", "Expected hours", "Logged hours", "Utilisation"], rows);
    }
}
