#pragma warning disable MA0006 // Status codes are compared ordinally, which == already does.
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Authentication;
using WorkLens.Application.Work;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Company events, registration and attendance (EVT).</summary>
public sealed class EventService(WorkLensDbContext db, AccountAccess writes, WorkLogRules rules, IPermissionLookup permissions, TimeProvider clock)
    : IEventService
{
    private const string Link = "/events";
    private static readonly string[] Types = ["MEETING", "TRAINING", "TOWN_HALL", "CELEBRATION", "OTHER"];

    public async Task<IReadOnlyList<EventView>> ListAsync(Guid callerId, CancellationToken cancellationToken = default)
    {
        var events = await db.Set<CompanyEvent>().AsNoTracking().OrderByDescending(entry => entry.StartsAt).Take(200).ToListAsync(cancellationToken);
        var ids = events.Select(entry => entry.Id).ToList();
        var seats = await db.Set<EventRegistration>().AsNoTracking().Where(entry => ids.Contains(entry.EventId)).ToListAsync(cancellationToken);
        return
        [
            .. events.Select(entry => new EventView(entry.Id, entry.Title, entry.Description, entry.StartsAt, entry.EndsAt, entry.Location, entry.Capacity, entry.Status,
                seats.Count(seat => seat.EventId == entry.Id), seats.Exists(seat => seat.EventId == entry.Id && seat.EmployeeId == callerId), entry.EventType, entry.Mandatory, entry.TeamId, entry.ActivityTypeId)),
        ];
    }

    public async Task SaveAsync(Guid callerId, Guid? eventId, EventInput input, CancellationToken cancellationToken = default)
    {
        var title = WorkRules.Text(input.Title, "title", 150, 3);
        var starts = WorkRules.Required(input.StartsAt, "startsAt");
        var ends = WorkRules.Required(input.EndsAt, "endsAt");
        if (ends <= starts || input.Capacity is < 1)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "endsAt", ["RANGE"]);
        }

        var type = await CheckChoicesAsync(input, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await writes.LockWritesAsync(cancellationToken);
        var entry = eventId is null ? null : await FindAsync(eventId.Value, cancellationToken);
        var moved = entry is not null && (entry.StartsAt != starts || entry.EndsAt != ends);
        if (entry is null)
        {
            entry = new CompanyEvent { Title = title, StartsAt = starts, EndsAt = ends, Status = "SCHEDULED" };
            db.Set<CompanyEvent>().Add(entry);
        }
        else if (entry.Status != "SCHEDULED")
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }

        entry.Title = title;
        entry.StartsAt = starts;
        entry.EndsAt = ends;
        entry.Description = WorkRules.Optional(input.Description, "description", 2000);
        entry.Location = WorkRules.Optional(input.Location, "location", 200);
        entry.Capacity = input.Capacity;
        entry.EventType = type;
        entry.Mandatory = input.Mandatory;
        entry.TeamId = input.TeamId;
        entry.ActivityTypeId = input.ActivityTypeId;
        if (moved)
        {
            await MoveLogsAsync(entry, cancellationToken);
            await NotifyRegisteredAsync(entry, callerId, $"{entry.Title} was rescheduled", cancellationToken);
        }

        if (entry.Mandatory)
        {
            await EnrolAsync(entry, callerId, cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task CancelAsync(Guid callerId, Guid eventId, CancellationToken cancellationToken = default)
    {
        var entry = await FindAsync(eventId, cancellationToken);
        entry.Status = "CANCELLED";
        var logs = await db.Set<WorkLog>().Where(log => log.EventId == eventId).ToListAsync(cancellationToken);
        foreach (var log in logs)
        {
            await rules.EnsureUnlockedAsync(log.EmployeeId, log.WorkDate, cancellationToken);
        }

        db.Set<WorkLog>().RemoveRange(logs);
        await NotifyRegisteredAsync(entry, callerId, $"{entry.Title} was cancelled", cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RegisterAsync(Guid callerId, Guid eventId, bool join, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await writes.LockWritesAsync(cancellationToken);
        var entry = await FindAsync(eventId, cancellationToken);
        var seat = await db.Set<EventRegistration>().FirstOrDefaultAsync(item => item.EventId == eventId && item.EmployeeId == callerId, cancellationToken);
        if (entry.Status != "SCHEDULED")
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }

        if (!join && entry.Mandatory)
        {
            throw new DomainException(ErrorCodes.EventMandatory);
        }

        if (join && seat is null)
        {
            if (entry.TeamId is { } team && !await db.TeamMemberships.AnyAsync(membership => membership.EmployeeId == callerId && membership.TeamId == team, cancellationToken))
            {
                throw new DomainException(ErrorCodes.InvalidState);
            }

            var taken = await db.Set<EventRegistration>().CountAsync(item => item.EventId == eventId, cancellationToken);
            if (taken >= entry.Capacity)
            {
                throw new DomainException(ErrorCodes.EventFull);
            }

            db.Set<EventRegistration>().Add(new EventRegistration { EventId = eventId, EmployeeId = callerId });
        }
        else if (!join && seat is not null)
        {
            db.Set<EventRegistration>().Remove(seat);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Attendee>> AttendeesAsync(Guid eventId, CancellationToken cancellationToken = default)
    {
        var seats = await db.Set<EventRegistration>().AsNoTracking().Where(entry => entry.EventId == eventId).ToListAsync(cancellationToken);
        var names = await WorkRules.NamesAsync(db, cancellationToken);
        return [.. seats.Select(seat => new Attendee(seat.EmployeeId, names.GetValueOrDefault(seat.EmployeeId, string.Empty), seat.Attended)).OrderBy(person => person.Name, StringComparer.OrdinalIgnoreCase)];
    }

    public async Task MarkAttendanceAsync(Guid callerId, Guid eventId, Guid employeeId, bool attended, CancellationToken cancellationToken = default)
    {
        await EnsureMayMarkAsync(callerId, employeeId, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await writes.LockWritesAsync(cancellationToken);
        var entry = await FindAsync(eventId, cancellationToken);
        // Times are kept as typed, so "started" is judged by the local clock.
        if (entry.Status == "CANCELLED" || entry.StartsAt > clock.GetLocalNow().DateTime)
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }

        var seat = await db.Set<EventRegistration>().FirstOrDefaultAsync(item => item.EventId == eventId && item.EmployeeId == employeeId, cancellationToken) ?? throw WorkRules.NotFound();
        seat.Attended = attended;
        await SyncLogAsync(entry, employeeId, attended, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Organisers mark anyone; everyone else only checks themselves in (EVT-04).</summary>
    private async Task EnsureMayMarkAsync(Guid callerId, Guid employeeId, CancellationToken cancellationToken)
    {
        if (callerId == employeeId)
        {
            return;
        }

        var snapshot = await permissions.GetAccessSnapshotAsync(callerId, cancellationToken);
        if (snapshot?.Permissions.Contains(PermissionCatalog.EventsManage) != true)
        {
            throw new DomainException(ErrorCodes.Forbidden);
        }
    }

    private static DateOnly DayOf(CompanyEvent entry) => DateOnly.FromDateTime(entry.StartsAt);

    private static int MinutesOf(CompanyEvent entry) => Math.Max(1, (int)(entry.EndsAt - entry.StartsAt).TotalMinutes);

    // Attendance of an event with an activity type is a work log; taking it back removes the log.
    private async Task SyncLogAsync(CompanyEvent entry, Guid employeeId, bool attended, CancellationToken cancellationToken)
    {
        var log = await db.Set<WorkLog>().FirstOrDefaultAsync(item => item.EventId == entry.Id && item.EmployeeId == employeeId, cancellationToken);
        if (!attended)
        {
            if (log is not null)
            {
                await rules.EnsureUnlockedAsync(employeeId, log.WorkDate, cancellationToken);
                db.Set<WorkLog>().Remove(log);
            }

            return;
        }

        if (log is not null || entry.ActivityTypeId is not { } activity)
        {
            return;
        }

        var date = DayOf(entry);
        await rules.EnsureUnlockedAsync(employeeId, date, cancellationToken);
        await rules.EnsureFitsAsync(employeeId, null, date, MinutesOf(entry), cancellationToken);
        db.Set<WorkLog>().Add(new WorkLog { EmployeeId = employeeId, WorkDate = date, ActivityTypeId = activity, EventId = entry.Id, Minutes = MinutesOf(entry), Note = entry.Title });
    }

    private async Task MoveLogsAsync(CompanyEvent entry, CancellationToken cancellationToken)
    {
        var logs = await db.Set<WorkLog>().Where(log => log.EventId == entry.Id).ToListAsync(cancellationToken);
        foreach (var log in logs)
        {
            await rules.EnsureUnlockedAsync(log.EmployeeId, log.WorkDate, cancellationToken);
            await rules.EnsureUnlockedAsync(log.EmployeeId, DayOf(entry), cancellationToken);
            await rules.EnsureFitsAsync(log.EmployeeId, log.Id, DayOf(entry), MinutesOf(entry), cancellationToken);
            log.WorkDate = DayOf(entry);
            log.Minutes = MinutesOf(entry);
        }
    }

    private async Task<string> CheckChoicesAsync(EventInput input, CancellationToken cancellationToken)
    {
        var type = string.IsNullOrEmpty(input.EventType) ? "MEETING" : input.EventType;
        if (!Types.Contains(type, StringComparer.Ordinal))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "eventType", ["FORMAT"]);
        }

        if (input.TeamId is { } team && !await db.Teams.AnyAsync(item => item.Id == team && item.IsActive, cancellationToken))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "teamId", ["FORMAT"]);
        }

        if (input.ActivityTypeId is { } activity && !await db.ActivityTypes.AnyAsync(item => item.Id == activity && item.IsActive, cancellationToken))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "activityTypeId", ["FORMAT"]);
        }

        return type;
    }

    // Everyone eligible for a mandatory event is registered and told about it.
    private async Task EnrolAsync(CompanyEvent entry, Guid callerId, CancellationToken cancellationToken)
    {
        var registered = await db.Set<EventRegistration>().Where(seat => seat.EventId == entry.Id).Select(seat => seat.EmployeeId).ToListAsync(cancellationToken);
        var missing = await db.Employees.Where(person => person.IsActive && (entry.TeamId == null || db.TeamMemberships.Any(membership => membership.TeamId == entry.TeamId && membership.EmployeeId == person.Id)) && !registered.Contains(person.Id))
            .Select(person => person.Id).ToListAsync(cancellationToken);
        if (registered.Count + missing.Count > entry.Capacity)
        {
            throw new DomainException(ErrorCodes.EventFull);
        }

        foreach (var id in missing)
        {
            db.Set<EventRegistration>().Add(new EventRegistration { EventId = entry.Id, EmployeeId = id });
            WorkRules.Notify(db, id, callerId, $"You are expected at {entry.Title}", Link);
        }
    }

    private async Task NotifyRegisteredAsync(CompanyEvent entry, Guid callerId, string title, CancellationToken cancellationToken)
    {
        var registered = await db.Set<EventRegistration>().Where(seat => seat.EventId == entry.Id).Select(seat => seat.EmployeeId).ToListAsync(cancellationToken);
        registered.ForEach(id => WorkRules.Notify(db, id, callerId, title, Link));
    }

    private async Task<CompanyEvent> FindAsync(Guid eventId, CancellationToken cancellationToken) =>
        await db.Set<CompanyEvent>().SingleOrDefaultAsync(entry => entry.Id == eventId, cancellationToken) ?? throw WorkRules.NotFound();
}
