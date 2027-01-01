#pragma warning disable MA0016 // Callers add to the returned set.
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Calendar;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Work;

/// <summary>How many minutes a person is expected to work on each date (LVE-05).</summary>
public sealed class WorkingDays(WorkLensDbContext db, IWeekOffService weekOffs)
{
    private const int FullDayMinutes = 480;

    public async Task<IReadOnlyDictionary<DateOnly, int>> ExpectedAsync(Guid employeeId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var person = await db.Employees.AsNoTracking().SingleAsync(employee => employee.Id == employeeId, cancellationToken);
        var off = await OffDatesAsync(person.OfficeId, from, to, cancellationToken);
        var leave = await db.Set<LeaveRequest>().AsNoTracking()
            .Where(entry => entry.EmployeeId == employeeId && entry.Status == "APPROVED" && entry.FromDate <= to && entry.ToDate >= from
                // Informational leave such as work from home is still a working day.
                && !db.LeaveTypes.Any(type => type.Id == entry.LeaveTypeId && type.Behavior == LeaveBehavior.Informational))
            .ToListAsync(cancellationToken);
        return Enumerable.Range(0, to.DayNumber - from.DayNumber + 1).Select(from.AddDays).ToDictionary(
            date => date,
            date =>
            {
                if (off.Contains(date) || date < person.JoinDate)
                {
                    return 0;
                }

                var taken = leave.Find(entry => entry.FromDate <= date && entry.ToDate >= date);
                if (taken is null)
                {
                    return FullDayMinutes;
                }

                return taken.HalfDay ? FullDayMinutes / 2 : 0;
            });
    }

    /// <summary>Approved full-day time off; informational leave does not count.</summary>
    public Task<bool> IsOnLeaveAsync(Guid employeeId, DateOnly date, CancellationToken cancellationToken) =>
        db.Set<LeaveRequest>().AnyAsync(
            entry => entry.EmployeeId == employeeId && entry.Status == "APPROVED" && !entry.HalfDay && entry.FromDate <= date && entry.ToDate >= date
                && !db.LeaveTypes.Any(type => type.Id == entry.LeaveTypeId && type.Behavior == LeaveBehavior.Informational),
            cancellationToken);

    /// <summary>Week-offs and holidays of an office; Saturday and Sunday without one.</summary>
    public async Task<HashSet<DateOnly>> OffDatesAsync(Guid? officeId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        if (officeId is not { } office)
        {
            return [.. Enumerable.Range(0, to.DayNumber - from.DayNumber + 1).Select(from.AddDays).Where(date => date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)];
        }

        var off = (await weekOffs.ResolveAsync(office, from, to, cancellationToken)).Where(day => day.IsWeekOff).Select(day => day.Date).ToHashSet();
        var holidays = await db.Holidays.Where(holiday => holiday.OfficeId == office && holiday.Date >= from && holiday.Date <= to)
            .Select(holiday => holiday.Date).ToListAsync(cancellationToken);
        off.UnionWith(holidays);
        return off;
    }
}
