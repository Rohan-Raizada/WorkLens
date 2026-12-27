#pragma warning disable MA0006 // Status codes and names are compared ordinally, which == already does.
using Microsoft.EntityFrameworkCore;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Demo;

/// <summary>Office, lists, roles, people, reporting lines and the team.</summary>
internal static class DemoOrganisation
{
    public static async Task AddAsync(WorkLensDbContext db, DemoContext data, string passwordHash, CancellationToken cancellationToken)
    {
        AddOffice(db, data);
        await AddListsAsync(db, data, cancellationToken);
        var roles = await AddRolesAsync(db, cancellationToken);
        AddPeople(db, data, roles, passwordHash);
        data.Team = new Team { Name = "Phoenix (Demo)", Description = "Builds the Phoenix customer portal." };
        db.Add(data.Team);
        foreach (var person in DemoPeople.All.Where(DemoPeople.InTeam))
        {
            db.Add(new TeamMembership { TeamId = data.Team.Id, EmployeeId = data.Id(person.Login) });
        }

        // The lead is set afterwards: a team and its lead cannot be inserted in one step.
        await db.SaveChangesAsync(cancellationToken);
        data.Team.LeadId = data.Id("tech.lead");
    }

    /// <summary>Marks the lead roles once, so an administrator can change the choice afterwards.</summary>
    public static async Task MarkLeadRolesAsync(WorkLensDbContext db, CancellationToken cancellationToken)
    {
        const string marker = "seed.demoLeadLeave";
        if (await db.SystemSettings.AnyAsync(setting => setting.Key == marker, cancellationToken))
        {
            return;
        }

        var permission = await db.Permissions.SingleAsync(entry => entry.Code == PermissionCatalog.LeavesUncounted, cancellationToken);
        var roles = await db.Roles.Where(role => DemoPeople.UncountedRoles.Contains(role.Name)).Select(role => role.Id).ToListAsync(cancellationToken);
        var marked = await db.RolePermissions.Where(link => link.PermissionId == permission.Id).Select(link => link.RoleId).ToListAsync(cancellationToken);
        db.AddRange(roles.Except(marked).Select(id => new RolePermissionGrant { RoleId = id, PermissionId = permission.Id }));
        db.Add(new SystemSetting { Key = marker, Value = "true" });
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Once: of the demo job roles, only managers and above can be chosen as project owners.</summary>
    public static async Task MarkOwnerRolesAsync(WorkLensDbContext db, CancellationToken cancellationToken)
    {
        const string marker = "seed.demoProjectOwners";
        if (await db.SystemSettings.AnyAsync(setting => setting.Key == marker, cancellationToken))
        {
            return;
        }

        var permission = await db.Permissions.SingleAsync(entry => entry.Code == PermissionCatalog.ProjectsOwn, cancellationToken);
        var roles = await db.Roles.Where(role => DemoPeople.JobRoles.Contains(role.Name))
            .Select(role => new { role.Id, role.Name }).ToListAsync(cancellationToken);
        var ids = roles.Select(role => role.Id).ToList();
        var held = await db.RolePermissions.Where(link => link.PermissionId == permission.Id && ids.Contains(link.RoleId)).ToListAsync(cancellationToken);
        var owners = roles.Where(role => DemoPeople.OwnerRoles.Contains(role.Name, StringComparer.Ordinal)).Select(role => role.Id).ToList();
        db.RemoveRange(held.Where(link => !owners.Contains(link.RoleId)));
        db.AddRange(owners.Except(held.Select(link => link.RoleId)).Select(id => new RolePermissionGrant { RoleId = id, PermissionId = permission.Id }));
        db.Add(new SystemSetting { Key = marker, Value = "true" });
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Once: there is one CEO, one CTO and one Vice President.</summary>
    public static async Task MarkSingleRolesAsync(WorkLensDbContext db, CancellationToken cancellationToken)
    {
        const string marker = "seed.demoSingleRoles";
        if (await db.SystemSettings.AnyAsync(setting => setting.Key == marker, cancellationToken))
        {
            return;
        }

        var roles = await db.Roles.Where(role => DemoPeople.SingleRoles.Contains(role.Name)).ToListAsync(cancellationToken);
        roles.ForEach(role => role.IsSingleHolder = true);
        db.Add(new SystemSetting { Key = marker, Value = "true" });
        await db.SaveChangesAsync(cancellationToken);
    }

    private static void AddOffice(WorkLensDbContext db, DemoContext data)
    {
        data.Office = new Office { Code = "DEMO", Name = "Pune (Demo)", TimeZoneId = "Asia/Kolkata" };
        db.Add(data.Office);
        var year = data.Today.Year;
        (DateOnly Date, string Name, HolidayKind Kind)[] holidays =
        [
            (new(year, 1, 26), "Republic Day", HolidayKind.Public), (new(year, 8, 15), "Independence Day", HolidayKind.Public),
            (new(year, 10, 2), "Gandhi Jayanti", HolidayKind.Public), (new(year, 12, 25), "Christmas", HolidayKind.Public),
            (new(year + 1, 1, 1), "New Year", HolidayKind.Company), (new(year + 1, 1, 26), "Republic Day", HolidayKind.Public),
        ];
        db.AddRange(holidays.Select(day => new Holiday { OfficeId = data.Office.Id, Date = day.Date, Name = day.Name, Kind = day.Kind }));
    }

    private static async Task AddListsAsync(WorkLensDbContext db, DemoContext data, CancellationToken cancellationToken)
    {
        foreach (var (name, bucket) in new[] { ("Development", ReportingBucket.Other), ("Code review", ReportingBucket.Other), ("Meetings", ReportingBucket.Meeting), ("Learning", ReportingBucket.Learning), ("Company event", ReportingBucket.CompanyActivity) })
        {
            var found = await db.ActivityTypes.FirstOrDefaultAsync(entry => entry.Name == name, cancellationToken)
                ?? db.Add(new ActivityType { Code = Code(name), Name = name, Bucket = bucket }).Entity;
            data.Activities[name] = found.Id;
        }

        foreach (var name in new[] { "Waiting for client", "Environment issue", "Dependency" })
        {
            var found = await db.BlockerTypes.FirstOrDefaultAsync(entry => entry.Name == name, cancellationToken)
                ?? db.Add(new BlockerType { Code = Code(name), Name = name }).Entity;
            data.BlockerTypes[name] = found.Id;
        }

        foreach (var name in new[] { "Feature work", "Bug fixing", "Support" })
        {
            if (!await db.Set<WorkCategory>().AnyAsync(entry => entry.Name == name, cancellationToken))
            {
                db.Add(new WorkCategory { Code = Code(name), Name = name });
            }
        }

        await AddLeaveTypesAsync(db, data, cancellationToken);
    }

    private static async Task AddLeaveTypesAsync(WorkLensDbContext db, DemoContext data, CancellationToken cancellationToken)
    {
        (string Name, LeaveBehavior Behavior, decimal Days)[] types =
        [
            ("Casual leave", LeaveBehavior.Standard, 12), ("Sick leave", LeaveBehavior.Standard, 10),
            ("Comp off", LeaveBehavior.CompOff, 0), ("Work from home", LeaveBehavior.Informational, 0),
        ];
        foreach (var (name, behavior, days) in types)
        {
            var type = await db.LeaveTypes.FirstOrDefaultAsync(entry => entry.Name == name, cancellationToken);
            if (type is null)
            {
                var paid = behavior != LeaveBehavior.Informational;
                type = db.Add(new LeaveType { Code = Code(name), Name = name, Behavior = behavior, RequiresApproval = paid, DeductsFromBalance = paid, AllowHalfDay = paid }).Entity;
                if (days > 0)
                {
                    db.Add(new LeaveTypeEntitlement { LeaveTypeId = type.Id, FromYear = data.Today.Year, Days = days });
                }
            }

            data.LeaveTypes[name] = type.Id;
        }
    }

    private static string Code(string name) => "DEMO_" + name.Replace(' ', '_').ToUpperInvariant();

    private static async Task<Dictionary<string, Guid>> AddRolesAsync(WorkLensDbContext db, CancellationToken cancellationToken)
    {
        var permissions = await db.Permissions.ToDictionaryAsync(entry => entry.Code, entry => entry.Id, StringComparer.Ordinal, cancellationToken);
        var roles = await db.Roles.ToDictionaryAsync(role => role.Name, role => role.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);
        foreach (var name in DemoPeople.JobRoles.Where(name => !roles.ContainsKey(name)))
        {
            var starter = DemoPeople.StarterFor(name);
            var role = new Role { Code = Code(name), Name = name, Description = starter.Description };
            db.Add(role);
            db.AddRange(starter.PermissionCodes.Select(code => new RolePermissionGrant { RoleId = role.Id, PermissionId = permissions[code] }));
            roles[name] = role.Id;
        }

        // The Admin/HR starter role can be renamed or deleted, so it is found by its code.
        roles[DemoPeople.Hr] = await db.Roles.Where(role => role.Code == "admin-hr").Select(role => role.Id).SingleAsync(cancellationToken);
        return roles;
    }

    private static void AddPeople(WorkLensDbContext db, DemoContext data, Dictionary<string, Guid> roles, string passwordHash)
    {
        var joined = data.Today.AddYears(-1);
        foreach (var person in DemoPeople.All)
        {
            AddPerson(db, data, person, roles, passwordHash);
        }

        db.AddRange(DemoPeople.All.Where(person => person.ReportsTo is not null).Select(person =>
            new EmployeeManagerAssignment { EmployeeId = data.Id(person.Login), ManagerId = data.Id(person.ReportsTo!), EffectiveFrom = joined }));
    }

    private static Employee AddPerson(WorkLensDbContext db, DemoContext data, DemoPerson person, Dictionary<string, Guid> roles, string passwordHash)
    {
        var employee = new Employee
        {
            EmployeeCode = $"DEMO-{DemoPeople.All.TakeWhile(other => other != person).Count() + 1:00}",
            Email = person.Login + DemoAccounts.Domain,
            DisplayName = person.Name,
            PasswordHash = passwordHash,
            MustChangePassword = false,
            JoinDate = data.Today.AddYears(-1),
            OfficeId = data.Office.Id,
        };
        data.People[person.Login] = employee;
        db.Add(employee);
        db.Add(new EmployeeRole { EmployeeId = employee.Id, RoleId = roles[person.Role], Scope = RoleAssignmentScope.Organization });
        return employee;
    }

    /// <summary>
    /// Adds the people a database seeded earlier does not have yet, then puts the demo reporting line in order.
    /// Does nothing when nobody is missing, so later changes made by hand stay.
    /// </summary>
    public static async Task AddMissingAsync(
        WorkLensDbContext db, DemoContext data, List<Employee> existing, string passwordHash, CancellationToken cancellationToken)
    {
        foreach (var account in existing)
        {
            data.People[account.Email[..^DemoAccounts.Domain.Length]] = account;
        }

        var missing = DemoPeople.All.Where(person => !data.People.ContainsKey(person.Login)).ToList();
        if (missing.Count == 0)
        {
            return;
        }

        data.Office = await db.Offices.SingleAsync(office => office.Code == "DEMO", cancellationToken);
        var team = await db.Teams.FirstOrDefaultAsync(entry => entry.Name == "Phoenix (Demo)", cancellationToken);
        var project = await db.Projects.FirstOrDefaultAsync(entry => entry.Code == "PHX", cancellationToken);
        var roles = await AddRolesAsync(db, cancellationToken);
        foreach (var person in missing)
        {
            var employee = AddPerson(db, data, person, roles, passwordHash);
            if (DemoPeople.InTeam(person))
            {
                if (team is not null)
                {
                    db.Add(new TeamMembership { TeamId = team.Id, EmployeeId = employee.Id });
                }

                if (project is not null)
                {
                    db.Add(new ProjectMember { ProjectId = project.Id, EmployeeId = employee.Id, JoinedOn = data.Today });
                }
            }
        }

        await SetReportingLineAsync(db, data, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SetReportingLineAsync(WorkLensDbContext db, DemoContext data, CancellationToken cancellationToken)
    {
        var ids = data.People.Values.Select(person => person.Id).ToList();
        var open = await db.EmployeeManagerAssignments.Where(line => line.EffectiveTo == null && ids.Contains(line.EmployeeId)).ToListAsync(cancellationToken);
        foreach (var person in DemoPeople.All.Where(person => person.ReportsTo is not null))
        {
            var current = open.Find(line => line.EmployeeId == data.Id(person.Login));
            if (current?.ManagerId == data.Id(person.ReportsTo!))
            {
                continue;
            }

            // A line that started today never took effect; an older one is closed and kept as history.
            if (current is not null && current.EffectiveFrom >= data.Today)
            {
                db.Remove(current);
            }
            else if (current is not null)
            {
                current.EffectiveTo = data.Today.AddDays(-1);
            }

            db.Add(new EmployeeManagerAssignment { EmployeeId = data.Id(person.Login), ManagerId = data.Id(person.ReportsTo!), EffectiveFrom = data.Today });
        }
    }
}
