using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Employees;
using WorkLens.Application.Security;
using WorkLens.Application.Teams;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Teams;
using WorkLens.Shared;
using WorkLens.Shared.Paging;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class TeamServiceTests(TestDatabase database) : IAsyncLifetime
{
    public Task InitializeAsync() => RunAsync(async (context, _) =>
    {
        await context.TeamMemberships.ExecuteDeleteAsync();
        return await context.Teams.IgnoreQueryFilters().ExecuteDeleteAsync();
    });

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>EMP-S63: the lead of a new team becomes a member.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S63")]
    public async Task Create_GivenALead_MakesThemAMember()
    {
        var lead = await PersonAsync();

        var team = await CreateAsync("Core", lead);

        (team.MemberCount, team.LeadId).ShouldBe((1, lead));
    }

    /// <summary>EMP-S64: two teams cannot differ only by case.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S64")]
    public async Task Create_GivenATakenName_IsRefused()
    {
        await CreateAsync("Core Platform");

        var failure = await Should.ThrowAsync<DomainException>(() => CreateAsync("core platform"));

        failure.ErrorCode.ShouldBe(ErrorCodes.TeamNameDuplicate);
    }

    /// <summary>EMP-S66: an inactive employee cannot lead a team.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S66")]
    public async Task Create_GivenAnInactiveLead_IsRefused()
    {
        var gone = await PersonAsync(isActive: false);

        var failure = await Should.ThrowAsync<DomainException>(() => CreateAsync("Core", gone));

        failure.ErrorCode.ShouldBe(ErrorCodes.TeamLeadInvalid);
    }

    /// <summary>EMP-S68: joining a second team keeps the first one.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S68")]
    public async Task Add_GivenAMemberOfAnotherTeam_KeepsBoth()
    {
        var person = await PersonAsync();
        var first = await CreateAsync("First", person);
        var second = await CreateAsync("Second");

        var result = await MembersAsync(service => service.AddAsync(second.Id, new MembersInput([person])));

        result.Added.ShouldBe([person]);
        var kept = await GetAsync(first.Id);
        (kept.MemberCount, kept.LeadId).ShouldBe((1, person));
        (await GetAsync(second.Id)).MemberCount.ShouldBe(1);
    }

    /// <summary>EMP-S69: adding a member again is not an error.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S69")]
    public async Task Add_GivenAnExistingMember_SkipsThem()
    {
        var person = await PersonAsync();
        var team = await CreateAsync("Core", person);

        var result = await MembersAsync(service => service.AddAsync(team.Id, new MembersInput([person])));

        result.Skipped.ShouldBe([person]);
        result.Added.ShouldBeEmpty();
    }

    /// <summary>EMP-S70: removing the lead leaves the team without one and says so.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S70")]
    public async Task Remove_GivenTheLead_ClearsTheLead()
    {
        var lead = await PersonAsync();
        var team = await CreateAsync("Core", lead);

        var wasLead = await MembersAsync(service => service.RemoveAsync(team.Id, lead));

        wasLead.ShouldBeTrue();
        (await GetAsync(team.Id)).LeadId.ShouldBeNull();
    }

    /// <summary>EMP-S71 and S72: only an empty team is deactivated; it then leaves the pickers.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S71")]
    [Trait("Scenario", "EMP-S72")]
    public async Task Update_DeactivatingATeam_NeedsItEmpty()
    {
        var person = await PersonAsync();
        var team = await CreateAsync("Core", person);

        var failure = await Should.ThrowAsync<DomainException>(() => SetActiveAsync(team.Id, false));
        failure.ErrorCode.ShouldBe(ErrorCodes.TeamHasMembers);
        await MembersAsync(service => service.RemoveAsync(team.Id, person));
        await SetActiveAsync(team.Id, false);

        (await TeamsAsync(service => service.ListAsync(includeInactive: false))).ShouldBeEmpty();
        await SetActiveAsync(team.Id, true);
        (await TeamsAsync(service => service.ListAsync(includeInactive: false))).Count.ShouldBe(1);
    }

    /// <summary>EMP-S74: saving over somebody else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S74")]
    public async Task Update_GivenStaleVersion_IsRefused()
    {
        var team = await CreateAsync("Core");
        var rename = new TeamInput("Renamed", null, null, true);
        await TeamsAsync(service => service.UpdateAsync(team.Id, team.Version, rename));

        var failure = await Should.ThrowAsync<DomainException>(
            () => TeamsAsync(service => service.UpdateAsync(team.Id, team.Version, rename)));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    /// <summary>EMP-S75: a renamed team keeps its ID, and people are shown with its current name.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S75")]
    public async Task Rename_KeepsTheIdAndShowsTheNewName()
    {
        var person = await PersonAsync();
        var team = await CreateAsync("Before", person);

        var renamed = await TeamsAsync(service => service.UpdateAsync(team.Id, team.Version, new("After", null, person, true)));

        renamed.Id.ShouldBe(team.Id);
        (await ListedAsync([person])).Single().TeamNames.ShouldBe(["After"]);
    }

    /// <summary>EMP-S76: members added to a team are in its lead's view at once.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S76")]
    public async Task AddingMembers_PutsThemInTheLeadsEmployeeList()
    {
        var lead = await PersonAsync();
        var joiner = await PersonAsync();
        var team = await CreateAsync("Core", lead);
        var before = await VisibleAsync(lead);

        await MembersAsync(service => service.AddAsync(team.Id, new MembersInput([joiner])));

        before.ShouldNotContain(joiner);
        (await ListedAsync(await VisibleAsync(lead))).Select(row => row.Id).ShouldBe([lead, joiner], ignoreOrder: true);
    }

    private Task<IReadOnlyList<Guid>> VisibleAsync(Guid callerId) => RunAsync(async (context, _) =>
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var scope = new EmployeeScope(context, new PermissionLookup(context, cache, Options.Create(new AuthOptions())));
        return (await scope.VisibleIdsAsync(callerId))!;
    });

    private Task<IReadOnlyList<EmployeeSummary>> ListedAsync(IReadOnlyList<Guid> visible) => RunAsync(async (context, access) =>
    {
        await using var scope = database.CreateScope();
        var service = new EmployeeService(context, access, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), TimeProvider.System);
        var page = await service.ListAsync(new PageRequest { Page = 1, PageSize = 25 }, new EmployeeQuery() with { VisibleIds = visible });
        return page.Items;
    });

    /// <summary>A deactivated employee leaves their team and stops being its lead.</summary>
    [Fact]
    public async Task DeactivatingTheLead_EmptiesTheTeam()
    {
        var lead = await PersonAsync();
        var team = await CreateAsync("Core", lead);

        await RunAsync(async (context, access) =>
        {
            var admin = await context.Employees.Where(entry => entry.Email == TestDatabase.AdminEmail)
                .Select(entry => entry.Id)
                .SingleAsync();
            var version = await context.Employees.AsNoTracking()
                .Where(entry => entry.Id == lead)
                .Select(entry => entry.RowVersion)
                .SingleAsync();
            await using var scope = database.CreateScope();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var lifecycle = new EmployeeLifecycleService(context, access, hasher, TimeProvider.System);
            await lifecycle.DeactivateAsync(admin, lead, Convert.ToBase64String(version));
            return true;
        });

        var after = await GetAsync(team.Id);
        (after.MemberCount, after.LeadId).ShouldBe((0, null));
    }

    private static bool Mentions(string? json, Guid id) =>
        json?.Contains(id.ToString(), StringComparison.OrdinalIgnoreCase) == true;

    private async Task<Guid> PersonAsync(bool isActive = true)
    {
        var unique = Guid.NewGuid().ToString("N");
        var employee = new Employee
        {
            EmployeeCode = "T" + unique[..10],
            Email = unique + "@worklens.test",
            DisplayName = "Team person",
            PasswordHash = "not-used",
            JoinDate = new DateOnly(2026, 1, 1),
            IsActive = isActive,
        };
        await RunAsync((context, _) =>
        {
            context.Employees.Add(employee);
            return context.SaveChangesAsync();
        });
        return employee.Id;
    }

    private async Task<T> RunAsync<T>(Func<WorkLensDbContext, AccountAccess, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var permissions = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        return await action(context, new AccountAccess(context, permissions, TimeProvider.System));
    }

    private Task<T> TeamsAsync<T>(Func<TeamService, Task<T>> action) =>
        RunAsync((context, access) => action(new TeamService(context, access)));

    private Task<T> MembersAsync<T>(Func<TeamMemberService, Task<T>> action) =>
        RunAsync((context, access) => action(new TeamMemberService(context, access)));

    private Task<TeamSummary> CreateAsync(string name, Guid? leadId = null) =>
        TeamsAsync(service => service.CreateAsync(new TeamInput(name, null, leadId, null)));

    private Task<TeamSummary> GetAsync(Guid teamId) => TeamsAsync(service => service.GetAsync(teamId));

    private async Task<TeamSummary> SetActiveAsync(Guid teamId, bool isActive)
    {
        var team = await GetAsync(teamId);
        var input = new TeamInput(team.Name, team.Description, team.LeadId, isActive);
        return await TeamsAsync(service => service.UpdateAsync(teamId, team.Version, input));
    }
}
