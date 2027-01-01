#pragma warning disable MA0006 // Status codes are compared ordinally, which == already does.
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Settings;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Work;

/// <summary>Timed nudges: escalating old blockers (BLK-03) and reminding people to log time (LOG-07).</summary>
public sealed class ReminderService(WorkLensDbContext db, WorkingDays days, ISettingsService settings, TimeProvider clock)
{
    private const int LookBackDays = 7;

    /// <summary>Tells the manager of whoever raised a blocker once it has been open too long.</summary>
    public async Task EscalateBlockersAsync(CancellationToken cancellationToken = default)
    {
        var limit = int.Parse((await settings.ValuesAsync(cancellationToken))[SettingKeys.EscalationDays], CultureInfo.InvariantCulture);
        var open = await db.Set<Blocker>().Where(blocker => blocker.Status == "OPEN" && blocker.EscalatedUtc == null).ToListAsync(cancellationToken);
        var today = WorkRules.Today(clock);
        foreach (var blocker in open)
        {
            var raised = DateOnly.FromDateTime(blocker.CreatedUtc.ToLocalTime());
            if (raised >= today)
            {
                continue;
            }

            var expected = await days.ExpectedAsync(blocker.RaisedById, raised.AddDays(1), today, cancellationToken);
            if (expected.Count(day => day.Value > 0) < limit)
            {
                continue;
            }

            var manager = await db.EmployeeManagerAssignments.Where(line => line.EmployeeId == blocker.RaisedById && line.EffectiveTo == null)
                .Select(line => (Guid?)line.ManagerId).FirstOrDefaultAsync(cancellationToken);
            var key = await db.Set<WorkTask>().Where(task => task.Id == blocker.TaskId).Select(task => task.Key).FirstOrDefaultAsync(cancellationToken);
            WorkRules.Notify(db, manager, Guid.Empty, $"Blocker on {key} has been open for {limit} working days", "/blockers");
            blocker.EscalatedUtc = clock.GetUtcNow().UtcDateTime;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>One reminder per person for their last working day, when nothing was logged on it.</summary>
    public async Task RemindMissingLogsAsync(CancellationToken cancellationToken = default)
    {
        var today = WorkRules.Today(clock);
        var people = await db.Employees.Where(person => person.IsActive).Select(person => person.Id).ToListAsync(cancellationToken);
        foreach (var person in people)
        {
            if (!await WorkTracking.AppliesAsync(db, person, cancellationToken))
            {
                continue;
            }

            var expected = await days.ExpectedAsync(person, today.AddDays(-LookBackDays), today.AddDays(-1), cancellationToken);
            var last = expected.Where(day => day.Value > 0).Select(day => (DateOnly?)day.Key).Max();
            if (last is not { } date || await db.Set<WorkLog>().AnyAsync(log => log.EmployeeId == person && log.WorkDate == date, cancellationToken))
            {
                continue;
            }

            var title = $"You have not logged time for {date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";
            if (!await db.Set<Notification>().AnyAsync(entry => entry.EmployeeId == person && entry.Title == title, cancellationToken))
            {
                WorkRules.Notify(db, person, Guid.Empty, title, "/logs");
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
