using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Calendar;
using WorkLens.Application.Employees;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Calendar;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class EmployeeDirectoryTests(TestDatabase database)
{
    /// <summary>EMP-S02: a manager sees themselves, their reports and the team they lead, once each.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S02")]
    public async Task Scope_GivenAManager_IsReportsAndLedTeamAndSelf()
    {
        var manager = await PersonAsync();
        var reports = new[] { await PersonAsync(), await PersonAsync(), await PersonAsync() };
        var team = new Team { Name = "Scope " + Guid.NewGuid().ToString("N")[..8], LeadId = manager };
        await RunAsync(async context =>
        {
            context.Teams.Add(team);
            await context.SaveChangesAsync();
            context.EmployeeManagerAssignments.AddRange(reports.Select(
                report => new EmployeeManagerAssignment { EmployeeId = report, ManagerId = manager, EffectiveFrom = new DateOnly(2026, 1, 1) }));
            return await context.SaveChangesAsync();
        });
        var members = new[] { reports[0], await PersonAsync(team.Id), await PersonAsync(team.Id), await PersonAsync(team.Id) };
        await RunAsync(async context =>
        {
            context.TeamMemberships.Add(new TeamMembership { TeamId = team.Id, EmployeeId = members[0] });
            return await context.SaveChangesAsync();
        });
        await PersonAsync();

        var visible = await RunAsync(async context =>
        {
            using var cache = new MemoryCache(new MemoryCacheOptions());
            var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
            return await new EmployeeScope(context, lookup).VisibleIdsAsync(manager);
        });

        visible!.Order().ShouldBe(reports.Concat(members.Skip(1)).Append(manager).Order());
    }

    /// <summary>CFG-S60: at most 366 days of the calendar are returned.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S60")]
    public async Task Calendar_GivenMoreThanAYear_IsRefused()
    {
        var from = new DateOnly(2027, 1, 1);

        var failure = await Should.ThrowAsync<DomainException>(() => RunAsync(
            context => new WeekOffService(context, null!, TimeProvider.System)
                .ResolveAsync(Guid.NewGuid(), from, from.AddDays(400))));

        failure.ErrorCode.ShouldBe(ErrorCodes.RangeTooLarge);
    }

    private async Task<Guid> PersonAsync(Guid? teamId = null)
    {
        var unique = Guid.NewGuid().ToString("N");
        var employee = new Employee
        {
            EmployeeCode = "D" + unique[..10],
            Email = unique + "@worklens.test",
            DisplayName = "Directory person",
            PasswordHash = "not-used",
            JoinDate = new DateOnly(2026, 1, 1),
        };
        await RunAsync(context =>
        {
            context.Employees.Add(employee);
            if (teamId is { } team)
            {
                context.TeamMemberships.Add(new TeamMembership { TeamId = team, EmployeeId = employee.Id });
            }

            return context.SaveChangesAsync();
        });
        return employee.Id;
    }

    private async Task<T> RunAsync<T>(Func<WorkLensDbContext, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<WorkLensDbContext>());
    }
}
