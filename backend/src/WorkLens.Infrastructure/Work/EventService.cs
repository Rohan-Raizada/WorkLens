#pragma warning disable MA0006 // Status codes are compared ordinally, which == already does.
using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Work;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Work;

/// <summary>Company events, registration and attendance (EVT).</summary>
public sealed class EventService(WorkLensDbContext db, AccountAccess writes) : IEventService
{
    public async Task<IReadOnlyList<EventView>> ListAsync(Guid callerId, CancellationToken cancellationToken = default)
    {
        var events = await db.Set<CompanyEvent>().AsNoTracking().OrderByDescending(entry => entry.StartsAt).Take(200).ToListAsync(cancellationToken);
        var ids = events.Select(entry => entry.Id).ToList();
        var seats = await db.Set<EventRegistration>().AsNoTracking().Where(entry => ids.Contains(entry.EventId)).ToListAsync(cancellationToken);
        return
        [
            .. events.Select(entry => new EventView(entry.Id, entry.Title, entry.Description, entry.StartsAt, entry.EndsAt, entry.Location, entry.Capacity, entry.Status,
                seats.Count(seat => seat.EventId == entry.Id), seats.Exists(seat => seat.EventId == entry.Id && seat.EmployeeId == callerId))),
        ];
    }

    public async Task SaveAsync(Guid? eventId, EventInput input, CancellationToken cancellationToken = default)
    {
        var title = WorkRules.Text(input.Title, "title", 150, 3);
        var starts = WorkRules.Required(input.StartsAt, "startsAt");
        var ends = WorkRules.Required(input.EndsAt, "endsAt");
        if (ends <= starts || input.Capacity is < 1)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "endsAt", ["RANGE"]);
        }

        var entry = eventId is null ? null : await FindAsync(eventId.Value, cancellationToken);
        if (entry is null)
        {
            entry = new CompanyEvent { Title = title, StartsAt = starts, EndsAt = ends, Status = "SCHEDULED" };
            db.Set<CompanyEvent>().Add(entry);
        }

        entry.Title = title;
        entry.StartsAt = starts;
        entry.EndsAt = ends;
        entry.Description = input.Description?.Trim();
        entry.Location = input.Location?.Trim();
        entry.Capacity = input.Capacity;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task CancelAsync(Guid callerId, Guid eventId, CancellationToken cancellationToken = default)
    {
        var entry = await FindAsync(eventId, cancellationToken);
        entry.Status = "CANCELLED";
        var registered = await db.Set<EventRegistration>().Where(seat => seat.EventId == eventId).Select(seat => seat.EmployeeId).ToListAsync(cancellationToken);
        registered.ForEach(id => WorkRules.Notify(db, id, callerId, $"{entry.Title} was cancelled", "/events"));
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

        if (join && seat is null)
        {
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

    public async Task MarkAttendanceAsync(Guid eventId, Guid employeeId, bool attended, CancellationToken cancellationToken = default)
    {
        if ((await FindAsync(eventId, cancellationToken)).Status == "CANCELLED")
        {
            throw new DomainException(ErrorCodes.InvalidState);
        }

        var seat = await db.Set<EventRegistration>().FirstOrDefaultAsync(entry => entry.EventId == eventId && entry.EmployeeId == employeeId, cancellationToken) ?? throw WorkRules.NotFound();
        seat.Attended = attended;
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<CompanyEvent> FindAsync(Guid eventId, CancellationToken cancellationToken) =>
        await db.Set<CompanyEvent>().SingleOrDefaultAsync(entry => entry.Id == eventId, cancellationToken) ?? throw WorkRules.NotFound();
}
