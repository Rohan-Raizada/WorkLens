#pragma warning disable MA0006 // Status codes and names are compared ordinally, which == already does.
using Microsoft.EntityFrameworkCore;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Demo;

/// <summary>The project, its members, tasks, comments and blockers.</summary>
internal static class DemoProject
{
    private const string OpenBlocker = "Payment sandbox keys have not arrived from the client.";

    private static readonly (string Title, string Status, string Priority, string Who, int DueIn, int Hours)[] Tasks =
    [
        ("Agree the release plan", "COMPLETED", "HIGH", "pm", -20, 8),
        ("Design the portal architecture", "COMPLETED", "HIGH", "senior.architect", -18, 24),
        ("Set up the build pipeline", "COMPLETED", "MEDIUM", "tech.lead", -12, 16),
        ("Sign-in and roles", "COMPLETED", "HIGH", "senior.dev", -8, 32),
        ("Customer profile screen", "IN_REVIEW", "MEDIUM", "dev.one", 2, 20),
        ("Order history API", "IN_PROGRESS", "HIGH", "dev.two", 4, 28),
        ("Payment integration", "BLOCKED", "URGENT", "senior.dev", -1, 40),
        ("Invoice download", "IN_PROGRESS", "MEDIUM", "junior.one", 6, 12),
        ("Fix date format on reports", "IN_PROGRESS", "LOW", "junior.two", -3, 4),
        ("Accessibility review", "TODO", "MEDIUM", "junior.three", 10, 10),
        ("Write onboarding guide", "TODO", "LOW", "trainee.one", 14, 8),
        ("Add unit tests for profile", "TODO", "MEDIUM", "trainee.two", 9, 12),
        ("Data migration dry run", "TODO", "HIGH", "architect", 12, 16),
        ("Old dashboard export", "CANCELLED", "LOW", "dev.one", -5, 6),
    ];

    public static void Add(WorkLensDbContext db, DemoContext data)
    {
        AddProject(db, data);
        foreach (var (task, index) in Tasks.Select((task, index) => (task, index)))
        {
            var entry = new WorkTask
            {
                Key = $"{data.Project.Code}-{index + 1}",
                ProjectId = data.Project.Id,
                Number = index + 1,
                Title = task.Title,
                Description = $"{task.Title} for the customer portal.",
                Priority = task.Priority,
                Status = task.Status,
                StatusBeforeBlock = task.Status == "BLOCKED" ? "IN_PROGRESS" : null,
                EstimateHours = task.Hours,
                DueDate = data.Today.AddDays(task.DueIn),
                AssigneeId = data.Id(task.Who),
            };
            data.Tasks.Add(entry);
            db.Add(entry);
        }

        AddDiscussion(db, data);
    }

    /// <summary>The open blocker was raised a while ago, so it shows as ageing and can be escalated.</summary>
    public static Task AgeAsync(WorkLensDbContext db, DemoContext data, CancellationToken cancellationToken) =>
        db.Set<Blocker>().Where(blocker => blocker.Description == OpenBlocker)
            .ExecuteUpdateAsync(set => set.SetProperty(blocker => blocker.CreatedUtc, data.NowUtc.AddDays(-9)), cancellationToken);

    private static void AddProject(WorkLensDbContext db, DemoContext data)
    {
        var started = data.Today.AddMonths(-3);
        data.Project = new Project
        {
            Code = "PHX",
            Name = "Phoenix Customer Portal",
            Description = "Self-service portal for customers.",
            Type = ProjectType.Billable,
            Status = ProjectStatus.Active,
            OwnerId = data.Id("senior.pm"),
            StartDate = started,
            EndDate = data.Today.AddMonths(4),
            EstimatedHours = 3200,
        };
        db.Add(data.Project);
        db.Add(new ProjectStatusHistory
        {
            ProjectId = data.Project.Id,
            FromStatus = ProjectStatus.Planned,
            ToStatus = ProjectStatus.Active,
            ChangedById = data.Id("senior.pm"),
            ChangedUtc = data.NowUtc.AddMonths(-3),
        });
        db.AddRange(DemoPeople.All.Where(DemoPeople.InTeam)
            .Select(person => new ProjectMember { ProjectId = data.Project.Id, EmployeeId = data.Id(person.Login), JoinedOn = started }));
    }

    private static void AddDiscussion(WorkLensDbContext db, DemoContext data)
    {
        var payment = data.Tasks[6];
        db.AddRange(
            new TaskComment { TaskId = payment.Id, AuthorId = data.Id("senior.dev"), Text = "Asked the client for sandbox keys." },
            new TaskComment { TaskId = payment.Id, AuthorId = data.Id("pm"), Text = "Following up with them this week." },
            new TaskComment { TaskId = data.Tasks[4].Id, AuthorId = data.Id("tech.lead"), Text = "Please add the empty state before merging." });
        db.AddRange(
            new Blocker
            {
                TaskId = payment.Id,
                BlockerTypeId = data.BlockerTypes["Waiting for client"],
                Description = OpenBlocker,
                RaisedById = data.Id("senior.dev"),
                OwnerId = data.Id("pm"),
                Severity = "HIGH",
                Status = "OPEN",
            },
            new Blocker
            {
                TaskId = data.Tasks[5].Id,
                BlockerTypeId = data.BlockerTypes["Environment issue"],
                Description = "Test database was down.",
                RaisedById = data.Id("dev.two"),
                OwnerId = data.Id("tech.lead"),
                Status = "RESOLVED",
                Resolution = "Restarted and added a health check.",
                ResolvedUtc = data.NowUtc.AddDays(-4),
            });
    }
}
