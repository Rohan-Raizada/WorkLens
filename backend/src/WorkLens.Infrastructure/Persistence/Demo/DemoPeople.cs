#pragma warning disable MA0048 // The cast of the demo data is kept in one place.
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Demo;

/// <summary>Accounts on this domain are test accounts and are never mailed.</summary>
public static class DemoAccounts
{
    public const string Domain = "@demo.worklens.test";
}

/// <summary>One demo person: who they are, their job role and whom they report to.</summary>
internal sealed record DemoPerson(string Login, string Name, string Role, string? ReportsTo);

internal static class DemoPeople
{
    public const string Hr = "Admin/HR";
    /// <summary>The job roles of the delivery team, then those above it, then quality.</summary>
    public static readonly string[] JobRoles =
    [
        "Senior Project Manager", "Project Manager", "Senior Technical Architect", "Technical Architect", "Technical Lead",
        "Senior Software Developer", "Software Developer", "Junior Software Developer", "Trainee",
        "CEO", "Vice President", "CTO", "Director of Technology", "Senior Quality Analyst", "Quality Analyst",
    ];

    /// <summary>These get a developer's permissions; every other job role leads people.</summary>
    private static readonly string[] Contributors =
        ["Senior Software Developer", "Software Developer", "Junior Software Developer", "Trainee", "Quality Analyst"];

    /// <summary>Leads and above: their leave is not counted and they earn no comp-off.</summary>
    public static readonly string[] UncountedRoles =
    [
        "Senior Project Manager", "Project Manager", "Senior Technical Architect", "Technical Architect", "Technical Lead",
        "Director of Technology", "CTO", "Vice President", "CEO",
    ];

    /// <summary>Managers and above, who can be chosen to own a project.</summary>
    public static readonly string[] OwnerRoles =
        ["Senior Project Manager", "Project Manager", "Director of Technology", "CTO", "Vice President", "CEO"];

    public static readonly string[] SingleRoles = ["CEO", "CTO", "Vice President"];

    private static readonly string[] OutsideTheTeam = [Hr, "CEO", "Vice President", "CTO", "Director of Technology"];

    public static readonly IReadOnlyList<DemoPerson> All =
    [
        new("hr.head", "Meera Kapoor", Hr, "vp"),
        new("hr.partner", "Arjun Nair", Hr, "hr.head"),
        new("senior.pm", "Kavita Rao", JobRoles[0], "cto"),
        new("pm", "Rahul Mehta", JobRoles[1], "senior.pm"),
        new("senior.architect", "Sanjay Iyer", JobRoles[2], "pm"),
        new("architect", "Neha Verma", JobRoles[3], "senior.architect"),
        new("tech.lead", "Vikram Singh", JobRoles[4], "architect"),
        new("senior.dev", "Priya Sharma", JobRoles[5], "tech.lead"),
        new("dev.one", "Amit Joshi", JobRoles[6], "tech.lead"),
        new("dev.two", "Sneha Kulkarni", JobRoles[6], "tech.lead"),
        new("junior.one", "Karan Patel", JobRoles[7], "tech.lead"),
        new("junior.two", "Ananya Das", JobRoles[7], "tech.lead"),
        new("junior.three", "Rohit Bansal", JobRoles[7], "tech.lead"),
        new("trainee.one", "Ishita Roy", JobRoles[8], "tech.lead"),
        new("trainee.two", "Manav Gupta", JobRoles[8], "tech.lead"),
        new("ceo", "Aditya Malhotra", JobRoles[9], null),
        new("vp", "Farah Khan", JobRoles[10], "ceo"),
        new("cto", "Nikhil Menon", JobRoles[11], "ceo"),
        new("director", "Ritu Saxena", JobRoles[12], "cto"),
        new("senior.qa", "Deepak Pillai", JobRoles[13], "pm"),
        new("qa", "Pooja Shetty", JobRoles[14], "senior.qa"),
    ];

    public static StarterRole StarterFor(string jobRole) =>
        StarterRoles.All.Single(role => string.Equals(
            role.Code, Contributors.Contains(jobRole, StringComparer.Ordinal) ? "developer" : "manager", StringComparison.Ordinal));

    public static bool InTeam(DemoPerson person) => !OutsideTheTeam.Contains(person.Role, StringComparer.Ordinal);
}

/// <summary>What later steps of the seeder need to refer to.</summary>
internal sealed class DemoContext
{
    public required DateOnly Today { get; init; }

    public required DateTime NowUtc { get; init; }

    public Dictionary<string, Employee> People { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, Guid> Activities { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, Guid> LeaveTypes { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, Guid> BlockerTypes { get; } = new(StringComparer.Ordinal);

    public Office Office { get; set; } = null!;

    public Team Team { get; set; } = null!;

    public Project Project { get; set; } = null!;

    public List<WorkTask> Tasks { get; } = [];

    public DateOnly Monday => Today.AddDays(-(((int)Today.DayOfWeek + 6) % 7));

    public Guid Id(string login) => People[login].Id;

    public Guid? ManagerOf(string login) =>
        DemoPeople.All.Single(person => string.Equals(person.Login, login, StringComparison.Ordinal)).ReportsTo is { } manager ? Id(manager) : null;
}
