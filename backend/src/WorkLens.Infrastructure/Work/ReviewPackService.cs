#pragma warning disable MA0006 // Status codes are compared ordinally, which == already does.
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Authentication;
using WorkLens.Application.Employees;
using WorkLens.Application.Security;
using WorkLens.Application.Work;
using WorkLens.Domain.Common;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Infrastructure.Work;

/// <summary>Managers read their team's packs, never their own; every view is recorded.</summary>
public sealed class ReviewPackService(
    WorkLensDbContext db,
    IEmployeeScope scope,
    IPermissionLookup permissions,
    WorkingDays days,
    ICurrentUserContext currentUser,
    TimeProvider clock) : IReviewPackService
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public async Task<ReviewPack> BuildAsync(Guid callerId, Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        if (to < from || to.DayNumber - from.DayNumber > 366)
        {
            throw new DomainException(ErrorCodes.RangeTooLarge);
        }

        await EnsureMayReadAsync(callerId, employeeId, cancellationToken);
        var name = await db.Employees.Where(person => person.Id == employeeId).Select(person => person.DisplayName).SingleOrDefaultAsync(cancellationToken)
            ?? throw WorkRules.NotFound();
        var logs = await db.Set<WorkLog>().AsNoTracking().Where(log => log.EmployeeId == employeeId && log.WorkDate >= from && log.WorkDate <= to).ToListAsync(cancellationToken);
        var sections = new List<ReviewSection>
        {
            await SummaryAsync(employeeId, from, to, logs, cancellationToken),
            await ProjectsAsync(logs, cancellationToken),
            await TasksAsync(employeeId, logs, cancellationToken),
            await EventsAsync(employeeId, from, to, cancellationToken),
            await BlockersAsync(employeeId, from, to, cancellationToken),
            await LeaveAsync(employeeId, from, to, cancellationToken),
            await TimesheetsAsync(employeeId, from, to, cancellationToken),
        };
        await RecordViewAsync(callerId, employeeId, cancellationToken);
        return new ReviewPack(name, from, to, sections);
    }

    private static ReviewSection Section(string title, IReadOnlyList<string> columns, IEnumerable<IReadOnlyList<string>> rows) =>
        new(title, new ReportTable(columns, [.. rows]));

    private static string Hours(int minutes) => (minutes / 60m).ToString("0.##", Invariant);

    private static string Date(DateOnly date) => date.ToString("yyyy-MM-dd", Invariant);

    private async Task EnsureMayReadAsync(Guid callerId, Guid employeeId, CancellationToken cancellationToken)
    {
        var granted = (await permissions.GetAccessSnapshotAsync(callerId, cancellationToken))?.Permissions;
        if (granted?.Contains(P.ReportsViewAll) == true)
        {
            return;
        }

        var visible = granted?.Contains(P.ReportsViewTeam) == true && callerId != employeeId
            ? await scope.VisibleIdsAsync(callerId, cancellationToken)
            : [];
        if (visible is not null && !visible.Contains(employeeId))
        {
            throw new DomainException(ErrorCodes.Forbidden);
        }
    }

    private async Task<ReviewSection> SummaryAsync(Guid employeeId, DateOnly from, DateOnly to, List<WorkLog> logs, CancellationToken cancellationToken)
    {
        var expected = (await days.ExpectedAsync(employeeId, from, to, cancellationToken)).Values.Sum();
        var logged = logs.Sum(log => log.Minutes);
        var share = expected == 0 ? "-" : (logged * 100 / expected).ToString(Invariant) + "%";
        return Section("Summary", ["Hours logged", "Hours expected", "Utilisation"], [[Hours(logged), Hours(expected), share]]);
    }

    private async Task<ReviewSection> ProjectsAsync(List<WorkLog> logs, CancellationToken cancellationToken)
    {
        var names = await db.Projects.AsNoTracking().ToDictionaryAsync(project => project.Id, project => project.Name, cancellationToken);
        return Section("Projects", ["Project", "Hours"], logs.GroupBy(log => log.ProjectId)
            .Select(group => (IReadOnlyList<string>)[group.Key is { } id ? names.GetValueOrDefault(id, string.Empty) : "Company events", Hours(group.Sum(log => log.Minutes))]));
    }

    private async Task<ReviewSection> TasksAsync(Guid employeeId, List<WorkLog> logs, CancellationToken cancellationToken)
    {
        var worked = logs.Where(log => log.TaskId != null).Select(log => log.TaskId!.Value).Distinct().ToList();
        var tasks = await db.Set<WorkTask>().AsNoTracking().Where(task => worked.Contains(task.Id)).ToListAsync(cancellationToken);
        return Section("Tasks worked on", ["Task", "Title", "Status now", "Hours in period", "Assigned to them"], tasks.OrderBy(task => task.Key, StringComparer.Ordinal)
            .Select(task => (IReadOnlyList<string>)[task.Key, task.Title, task.Status, Hours(logs.Where(log => log.TaskId == task.Id).Sum(log => log.Minutes)), task.AssigneeId == employeeId ? "Yes" : "No"]));
    }

    private async Task<ReviewSection> EventsAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var rows = await db.Set<EventRegistration>().Where(seat => seat.EmployeeId == employeeId)
            .Join(db.Set<CompanyEvent>(), seat => seat.EventId, entry => entry.Id, (seat, entry) => new { seat.Attended, entry.Title, entry.EventType, entry.StartsAt, entry.Status })
            .Where(row => row.Status != "CANCELLED" && row.StartsAt >= start && row.StartsAt < end).ToListAsync(cancellationToken);
        return Section("Events and learning", ["Event", "Type", "Date", "Attended"], rows.OrderBy(row => row.StartsAt)
            .Select(row => (IReadOnlyList<string>)[row.Title, row.EventType, Date(DateOnly.FromDateTime(row.StartsAt)), row.Attended ? "Yes" : "No"]));
    }

    private async Task<ReviewSection> BlockersAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var start = from.ToDateTime(TimeOnly.MinValue);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var rows = await db.Set<Blocker>().AsNoTracking()
            .Where(blocker => (blocker.RaisedById == employeeId || blocker.OwnerId == employeeId) && blocker.CreatedUtc >= start && blocker.CreatedUtc < end)
            .OrderBy(blocker => blocker.CreatedUtc).ToListAsync(cancellationToken);
        return Section("Blockers", ["Raised", "Description", "Severity", "Their part", "Status"], rows.Select(blocker => (IReadOnlyList<string>)[
            Date(DateOnly.FromDateTime(blocker.CreatedUtc)), blocker.Description, blocker.Severity, blocker.RaisedById == employeeId ? "Raised it" : "Resolving it", blocker.Status]));
    }

    private async Task<ReviewSection> LeaveAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var rows = await db.Set<LeaveRequest>().AsNoTracking()
            .Where(leave => leave.EmployeeId == employeeId && leave.Status == "APPROVED" && leave.FromDate <= to && leave.ToDate >= from)
            .OrderBy(leave => leave.FromDate).ToListAsync(cancellationToken);
        return Section("Approved leave", ["From", "To", "Days"], rows.Select(leave => (IReadOnlyList<string>)[Date(leave.FromDate), Date(leave.ToDate), leave.Days.ToString("0.#", Invariant)]));
    }

    private async Task<ReviewSection> TimesheetsAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var rows = await db.Set<Timesheet>().AsNoTracking().Where(sheet => sheet.EmployeeId == employeeId && sheet.WeekStart >= from && sheet.WeekStart <= to)
            .OrderBy(sheet => sheet.WeekStart).ToListAsync(cancellationToken);
        return Section("Timesheets", ["Week of", "Status", "Hours"], rows.Select(sheet => (IReadOnlyList<string>)[Date(sheet.WeekStart), sheet.Status, Hours(sheet.TotalMinutes)]));
    }

    private async Task RecordViewAsync(Guid callerId, Guid employeeId, CancellationToken cancellationToken)
    {
        db.AuditLogEntries.Add(new AuditLogEntry
        {
            EntityName = "ReviewPack",
            EntityId = employeeId.ToString(),
            Action = "Viewed",
            ActorUserId = callerId,
            CorrelationId = currentUser.CorrelationId,
            OccurredUtc = clock.GetUtcNow().UtcDateTime,
        });
        await db.SaveChangesAsync(cancellationToken);
    }
}
