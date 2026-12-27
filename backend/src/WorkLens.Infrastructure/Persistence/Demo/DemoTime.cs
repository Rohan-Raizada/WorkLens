#pragma warning disable MA0006 // Status codes and names are compared ordinally, which == already does.
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Demo;

/// <summary>Leave, three weeks of work logs, timesheets, corrections and comp-off.</summary>
internal static class DemoTime
{
    private const int WeeksBack = 2;

    public static void Add(WorkLensDbContext db, DemoContext data)
    {
        var leave = AddLeave(db, data);
        var logs = Logs(data, leave).ToList();
        db.AddRange(logs);
        AddTimesheets(db, data, logs);
        AddHolidayWork(db, data);
    }

    private static List<LeaveRequest> AddLeave(WorkLensDbContext db, DemoContext data)
    {
        var lastWeek = data.Monday.AddDays(-7);
        var next = data.Monday.AddDays(7);
        LeaveRequest Request(string who, string type, DateOnly from, int length, string status, string reason, bool half = false) => new()
        {
            EmployeeId = data.Id(who),
            LeaveTypeId = data.LeaveTypes[type],
            FromDate = from,
            ToDate = from.AddDays(length - 1),
            HalfDay = half,
            Days = half ? 0.5m : length,
            Reason = reason,
            Status = status,
            DecidedById = status is "PENDING" or "CANCELLED" ? null : data.ManagerOf(who),
            Comment = status == "REJECTED" ? "Release week, please pick another date." : null,
        };
        List<LeaveRequest> requests =
        [
            Request("dev.one", "Casual leave", lastWeek.AddDays(1), 2, "APPROVED", "Family function"),
            Request("junior.two", "Sick leave", lastWeek.AddDays(3), 1, "APPROVED", "Fever"),
            Request("senior.dev", "Casual leave", next.AddDays(2), 2, "APPROVED", "Travel"),
            Request("dev.two", "Casual leave", next.AddDays(1), 1, "PENDING", "Personal work"),
            Request("junior.one", "Sick leave", next.AddDays(3), 1, "PENDING", "Medical appointment", half: true),
            Request("trainee.one", "Casual leave", next.AddDays(7), 3, "PENDING", "Exams"),
            Request("junior.three", "Casual leave", next.AddDays(4), 1, "REJECTED", "Trip"),
            Request("trainee.two", "Casual leave", next.AddDays(8), 1, "CANCELLED", "Plans changed"),
            Request("architect", "Work from home", next, 2, "APPROVED", "Internet installation"),
        ];
        db.AddRange(requests);
        return requests;
    }

    /// <summary>Two entries for each past working day; a few days are left short or empty on purpose.</summary>
    private static IEnumerable<WorkLog> Logs(DemoContext data, List<LeaveRequest> leave)
    {
        var first = data.Monday.AddDays(-7 * WeeksBack);
        var days = Enumerable.Range(0, data.Today.DayNumber - first.DayNumber).Select(first.AddDays)
            .Where(day => day.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !(day.Month == 12 && day.Day == 25))
            .ToList();
        var members = DemoPeople.All.Where(DemoPeople.InTeam).Select((person, index) => (person, index));
        foreach (var (person, index) in members)
        {
            var id = data.Id(person.Login);
            var mine = data.Tasks.Where(task => task.AssigneeId == id && task.Status != "CANCELLED").ToList();
            var away = leave.Where(entry => entry.EmployeeId == id && entry.Status == "APPROVED" && entry.LeaveTypeId != data.LeaveTypes["Work from home"]).ToList();
            foreach (var day in days.Where(day => !away.Exists(entry => entry.FromDate <= day && entry.ToDate >= day)))
            {
                if ((index + day.DayNumber) % 17 == 0)
                {
                    continue;
                }

                var task = mine.Count == 0 ? data.Tasks[index % 4] : mine[day.DayNumber % mine.Count];
                yield return Log(data, id, day, 360 - (index % 3 * 30), "Development", task);
                yield return Log(data, id, day, 90, (day.DayNumber + index) % 3 == 0 ? "Code review" : "Meetings", null);
            }
        }
    }

    private static WorkLog Log(DemoContext data, Guid employee, DateOnly day, int minutes, string activity, WorkTask? task) => new()
    {
        EmployeeId = employee,
        WorkDate = day,
        Minutes = minutes,
        ActivityTypeId = data.Activities[activity],
        ProjectId = data.Project.Id,
        TaskId = task?.Id,
        Note = task is null ? activity : $"Worked on {task.Title}",
    };

    private static void AddTimesheets(WorkLensDbContext db, DemoContext data, List<WorkLog> logs)
    {
        var members = DemoPeople.All.Where(DemoPeople.InTeam).ToList();
        Timesheet? approved = null;
        // The newest week with time in it awaits approval; on a Monday that is last week.
        var newest = logs.Max(log => log.WorkDate);
        var latest = newest.AddDays(-(((int)newest.DayOfWeek + 6) % 7));
        for (var back = WeeksBack; back >= 0; back--)
        {
            var start = latest.AddDays(-7 * back);
            foreach (var (person, index) in members.Select((person, index) => (person, index)))
            {
                var total = logs.Where(log => log.EmployeeId == data.Id(person.Login) && log.WorkDate >= start && log.WorkDate <= start.AddDays(6)).Sum(log => log.Minutes);
                var status = back > 0 ? "APPROVED" : (index % 4) switch { 0 => "SUBMITTED", 1 => "SUBMITTED", 2 => "REJECTED", _ => null };
                if (status is null || total == 0)
                {
                    continue;
                }

                var sheet = new Timesheet
                {
                    EmployeeId = data.Id(person.Login),
                    WeekStart = start,
                    Status = status,
                    TotalMinutes = total,
                    DecidedById = status == "SUBMITTED" ? null : data.ManagerOf(person.Login),
                    Comment = status == "REJECTED" ? "Please split the meeting time by topic." : null,
                };
                db.Add(sheet);
                approved ??= person.Login == "dev.two" && status == "APPROVED" ? sheet : null;
            }
        }

        if (approved is not null)
        {
            db.Add(new TimesheetCorrection
            {
                TimesheetId = approved.Id,
                RequestedById = approved.EmployeeId,
                Status = "PENDING",
                Reason = "Logged time on the wrong task",
                Changes = "Move three hours from review to development.",
            });
        }
    }

    private static void AddHolidayWork(WorkLensDbContext db, DemoContext data)
    {
        var saturday = data.Monday.AddDays(-2);
        foreach (var (who, status) in new[] { ("dev.one", "PENDING"), ("senior.dev", "APPROVED") })
        {
            var log = Log(data, data.Id(who), saturday, 300, "Development", data.Tasks[5]);
            log.HolidayReason = "Production release support";
            db.Add(log);
            db.Add(new CompOffCredit
            {
                EmployeeId = data.Id(who),
                WorkedDate = saturday,
                Days = 0.5m,
                Reason = "Production release support",
                Status = status,
                DecidedById = status == "APPROVED" ? data.ManagerOf(who) : null,
            });
        }
    }
}
