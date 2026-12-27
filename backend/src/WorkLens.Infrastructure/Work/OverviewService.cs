using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Employees;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Work;

/// <summary>Dashboard cards, audit log, setup checklist and feature switches.</summary>
public sealed class OverviewService(WorkLensDbContext db, IEmployeeScope scope, ITimesheetService timesheets, TimeProvider clock) : IOverviewService
{
    private const int AuditPageSize = 50;

    private static readonly (string Key, string Label)[] Switches =
    [
        ("tasks", "Tasks"), ("blockers", "Blockers"), ("leave", "Leave"), ("timesheets", "Timesheets"), ("events", "Events"), ("reports", "Reports"),
    ];

    public async Task<IReadOnlyList<DashboardCard>> DashboardAsync(Guid callerId, CancellationToken cancellationToken = default)
    {
        var today = WorkRules.Today(clock);
        var week = await timesheets.WeekAsync(callerId, today, cancellationToken);
        var todayMinutes = await db.Set<WorkLog>().Where(log => log.EmployeeId == callerId && log.WorkDate == today).SumAsync(log => log.Minutes, cancellationToken);
        var visible = await scope.VisibleIdsAsync(callerId, cancellationToken)
            ?? await db.Employees.Select(employee => employee.Id).ToListAsync(cancellationToken);
        var team = visible.Where(id => id != callerId).ToList();
        var cards = new List<DashboardCard>();
        if (await WorkTracking.AppliesAsync(db, callerId, cancellationToken))
        {
            cards.Add(Card("My open tasks", await db.Set<WorkTask>().CountAsync(task => task.AssigneeId == callerId && task.Status != "COMPLETED" && task.Status != "CANCELLED", cancellationToken), "/tasks"));
            cards.Add(new("Logged today", Hours(todayMinutes), "/logs"));
            cards.Add(new("Logged this week", $"{Hours(week.TotalMinutes)} of {Hours(week.ExpectedMinutes)}", "/timesheets"));
        }

        // A blocker tile appears only when there is one; unread notifications already show on the bell.
        var mine = await db.Set<Blocker>().CountAsync(blocker => blocker.RaisedById == callerId && blocker.Status == "OPEN", cancellationToken);
        if (mine > 0)
        {
            cards.Add(Card("My open blockers", mine, "/blockers"));
        }

        if (team.Count > 0)
        {
            var approvals = await scope.ApprovableIdsAsync(callerId, cancellationToken);
            var blocked = await db.Set<Blocker>().CountAsync(blocker => team.Contains(blocker.RaisedById) && blocker.Status == "OPEN", cancellationToken);
            if (blocked > 0)
            {
                cards.Add(Card("Team blockers", blocked, "/blockers"));
            }

            cards.Add(Card("Leave to decide", await db.Set<LeaveRequest>().CountAsync(entry => approvals.Contains(entry.EmployeeId) && entry.Status == "PENDING", cancellationToken), "/leave"));
            cards.Add(Card("Timesheets to approve", await db.Set<Timesheet>().CountAsync(sheet => approvals.Contains(sheet.EmployeeId) && sheet.Status == "SUBMITTED", cancellationToken), "/timesheets"));
        }

        return cards;
    }

    public async Task<AuditPage> AuditAsync(int page, string? entity, CancellationToken cancellationToken = default)
    {
        var entries = db.AuditLogEntries.AsNoTracking();
        // Sign-in sessions are still recorded, but would bury everything else; ask for them by name.
        entries = string.IsNullOrWhiteSpace(entity)
            ? entries.Where(entry => entry.EntityName != nameof(RefreshToken))
            : entries.Where(entry => entry.EntityName == entity);
        var total = await entries.CountAsync(cancellationToken);
        var rows = await entries.OrderByDescending(entry => entry.OccurredUtc).Skip((Math.Max(page, 1) - 1) * AuditPageSize).Take(AuditPageSize).ToListAsync(cancellationToken);
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        return new AuditPage(total,
            [.. rows.Select(entry => new AuditRow(entry.Id, entry.OccurredUtc, entry.ActorUserId is { } actor ? names.GetValueOrDefault(actor, string.Empty) : "System", entry.EntityName, entry.EntityId, entry.Action, entry.OldValuesJson, entry.NewValuesJson))]);
    }

    public async Task<WorkProfile> WorkProfileAsync(Guid callerId, CancellationToken cancellationToken = default) =>
        new(
            await WorkTracking.AppliesAsync(db, callerId, cancellationToken),
            await db.EmployeeRoles.AnyAsync(grant => grant.EmployeeId == callerId && grant.Role.IsSystemProtected, cancellationToken));

    public async Task<IReadOnlyList<SetupStep>> SetupAsync(CancellationToken cancellationToken = default) =>
    [
        new("Add an office", await db.Offices.AnyAsync(cancellationToken), "/admin/offices"),
        new("Add work categories", await db.WorkCategories.AnyAsync(cancellationToken), "/admin/categories"),
        new("Add activity types", await db.ActivityTypes.AnyAsync(cancellationToken), "/admin/activity-types"),
        new("Add leave types", await db.LeaveTypes.AnyAsync(cancellationToken), "/admin/leave-types"),
        new("Add blocker types", await db.BlockerTypes.AnyAsync(cancellationToken), "/admin/blocker-types"),
        new("Add holidays", await db.Holidays.AnyAsync(cancellationToken), "/admin/holidays"),
        new("Create a team", await db.Teams.AnyAsync(cancellationToken), "/teams"),
        new("Create a project", await db.Projects.AnyAsync(cancellationToken), "/projects"),
    ];

    public async Task<IReadOnlyList<FeatureSwitch>> SwitchesAsync(CancellationToken cancellationToken = default)
    {
        var off = await db.SystemSettings.Where(setting => setting.Key.StartsWith("feature.") && setting.Value == "false").Select(setting => setting.Key).ToListAsync(cancellationToken);
        return [.. Switches.Select(entry => new FeatureSwitch(entry.Key, entry.Label, !off.Contains("feature." + entry.Key, StringComparer.Ordinal)))];
    }

    public async Task SetSwitchAsync(string key, bool enabled, CancellationToken cancellationToken = default)
    {
        if (!Array.Exists(Switches, entry => string.Equals(entry.Key, key, StringComparison.Ordinal)))
        {
            throw WorkRules.NotFound();
        }

        var name = "feature." + key;
        var value = enabled ? "true" : "false";
        var setting = await db.SystemSettings.FirstOrDefaultAsync(entry => entry.Key == name, cancellationToken);
        if (setting is null)
        {
            db.SystemSettings.Add(new SystemSetting { Key = name, Value = value });
        }
        else
        {
            setting.Value = value;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static DashboardCard Card(string label, int count, string link) => new(label, count.ToString(CultureInfo.InvariantCulture), link);

    private static string Hours(int minutes) => (minutes / 60m).ToString("0.##", CultureInfo.InvariantCulture) + " h";
}
