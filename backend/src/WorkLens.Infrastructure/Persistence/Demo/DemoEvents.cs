#pragma warning disable MA0006 // Status codes and names are compared ordinally, which == already does.
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Demo;

/// <summary>Company events with registrations and attendance, and a few in-app notifications.</summary>
internal static class DemoEvents
{
    public static void Add(WorkLensDbContext db, DemoContext data)
    {
        var everyone = DemoPeople.All.Select(person => person.Login).ToList();
        var team = DemoPeople.All.Where(DemoPeople.InTeam).Select(person => person.Login).ToList();
        var past = data.Monday.AddDays(-10);
        AddEvent(db, data, ("Quarterly town hall", "TOWN_HALL", past, 60, true, null), everyone, attended: true);
        AddEvent(db, data, ("Security awareness training", "TRAINING", past.AddDays(1), 90, true, null), team, attended: true);
        AddEvent(db, data, ("Phoenix sprint planning", "MEETING", data.Today.AddDays(2), 60, true, data.Team.Id), team, attended: false);
        AddEvent(db, data, ("Tech talk: caching", "TRAINING", data.Today.AddDays(5), 45, false, null), team.Take(6).ToList(), attended: false);
        AddEvent(db, data, ("New year celebration", "CELEBRATION", data.Today.AddDays(8), 120, false, null), everyone.Take(9).ToList(), attended: false);
        db.Add(new CompanyEvent
        {
            Title = "Offsite planning",
            EventType = "OTHER",
            StartsAt = At(data.Today.AddDays(20)),
            EndsAt = At(data.Today.AddDays(20)).AddHours(3),
            Status = "CANCELLED",
            Description = "Postponed to next quarter.",
        });
        AddNotifications(db, data);
    }

    private static DateTime At(DateOnly day) => day.ToDateTime(new TimeOnly(15, 0));

    private static void AddEvent(
        WorkLensDbContext db, DemoContext data, (string Title, string Type, DateOnly Day, int Minutes, bool Mandatory, Guid? Team) details,
        List<string> people, bool attended)
    {
        var entry = new CompanyEvent
        {
            Title = details.Title,
            EventType = details.Type,
            StartsAt = At(details.Day),
            EndsAt = At(details.Day).AddMinutes(details.Minutes),
            Location = "Conference room 1",
            Capacity = 40,
            Mandatory = details.Mandatory,
            TeamId = details.Team,
            ActivityTypeId = data.Activities["Company event"],
            Status = "SCHEDULED",
        };
        db.Add(entry);
        foreach (var (login, index) in people.Select((login, index) => (login, index)))
        {
            // The last person on each list missed it.
            var came = attended && index < people.Count - 1;
            db.Add(new EventRegistration { EventId = entry.Id, EmployeeId = data.Id(login), Attended = came });
            if (came)
            {
                db.Add(new WorkLog
                {
                    EmployeeId = data.Id(login),
                    WorkDate = details.Day,
                    EventId = entry.Id,
                    Minutes = details.Minutes,
                    ActivityTypeId = data.Activities["Company event"],
                    Note = details.Title,
                });
            }
        }
    }

    /// <summary>Marked as already mailed: seeding must not send anything.</summary>
    private static void AddNotifications(WorkLensDbContext db, DemoContext data)
    {
        (string Who, string Title, string Link)[] notes =
        [
            ("tech.lead", "A timesheet needs your approval", "/timesheets"), ("tech.lead", "A leave request needs your decision", "/leave"),
            ("pm", "Blocker raised on PHX-7", "/blockers"), ("senior.dev", "You were assigned PHX-7: Payment integration", "/tasks"),
            ("dev.one", "Your leave request was approved", "/leave"), ("trainee.one", "You are expected at Phoenix sprint planning", "/events"),
        ];
        db.AddRange(notes.Select(note => new Notification { EmployeeId = data.Id(note.Who), Title = note.Title, Link = note.Link, EmailedUtc = data.NowUtc }));
    }
}
