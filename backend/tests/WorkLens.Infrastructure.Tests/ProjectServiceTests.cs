using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Authentication;
using WorkLens.Application.Projects;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Projects;
using WorkLens.Shared;
using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class ProjectServiceTests(TestDatabase database) : IAsyncLifetime
{
    private static readonly string[] Developer = [P.ProjectsView];
    private static readonly string[] Manager = [P.ProjectsView, P.ProjectsManage, P.ProjectsOwn, P.ProjectsMembersManage];
    private static readonly string[] Admin = [.. Manager, P.ReportsViewAll];

    private readonly FakeLookup _lookup = new();

    public Task InitializeAsync() => RunAsync(async context =>
    {
        await context.ProjectStatusHistory.ExecuteDeleteAsync();
        await context.ProjectMembers.ExecuteDeleteAsync();
        return await context.Projects.ExecuteDeleteAsync();
    });

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>PRJ-S01: a developer sees only the projects they belong to.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S01")]
    public async Task List_GivenADeveloper_ShowsOnlyTheirProjects()
    {
        var admin = await PersonAsync(Admin);
        var developer = await PersonAsync(Developer);
        var mine = await CreateAsync(admin, "MINE", "Mine");
        await CreateAsync(admin, "OTHER", "Other");
        await AddAsync(admin, mine.Id, developer);

        (await ListAsync(developer)).Select(item => item.Code).ShouldBe(["MINE"]);
    }

    /// <summary>PRJ-S02: a manager also sees the projects of people who report to them.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S02")]
    public async Task List_GivenAManager_IncludesTheirTeamsProjects()
    {
        var admin = await PersonAsync(Admin);
        var manager = await PersonAsync(Manager);
        var report = await PersonAsync(Developer);
        await ReportsToAsync(report, manager);
        await CreateAsync(manager, "OWN", "Owned");
        var team = await CreateAsync(admin, "TEAM", "Team work");
        await CreateAsync(admin, "NONE", "Unrelated");
        await AddAsync(admin, team.Id, report);

        (await ListAsync(manager)).Select(item => item.Code).ShouldBe(["OWN", "TEAM"]);
    }

    /// <summary>PRJ-S03: whoever may see all reports sees every project.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S03")]
    public async Task List_GivenOrganisationWideAccess_ShowsEverything()
    {
        var admin = await PersonAsync(Admin);
        var manager = await PersonAsync(Manager);
        await CreateAsync(manager, "THEIRS", "Theirs");

        (await ListAsync(admin)).Count.ShouldBe(1);
    }

    /// <summary>PRJ-S17: a code is never used twice.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S17")]
    public async Task Create_GivenATakenCodeOrName_IsRefused()
    {
        var admin = await PersonAsync(Admin);
        await CreateAsync(admin, "BILL", "Billing");

        var code = await Should.ThrowAsync<DomainException>(() => CreateAsync(admin, "BILL", "Another"));
        var name = await Should.ThrowAsync<DomainException>(() => CreateAsync(admin, "BIL2", "BILLING"));

        code.ErrorCode.ShouldBe(ErrorCodes.PrjCodeDuplicate);
        name.ErrorCode.ShouldBe(ErrorCodes.PrjNameDuplicate);
    }

    /// <summary>PRJ-S22: a manager cannot make somebody else the owner; an administrator can.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S22")]
    public async Task Create_ForAnotherOwner_NeedsOrganisationWideAccess()
    {
        var admin = await PersonAsync(Admin);
        var first = await PersonAsync(Manager);
        var second = await PersonAsync(Manager);

        var failure = await Should.ThrowAsync<DomainException>(
            () => CreateAsync(first, "ONE", "One", second));
        var made = await CreateAsync(admin, "TWO", "Two", second);

        failure.ErrorCode.ShouldBe(ErrorCodes.PrjOwnerNotAllowed);
        made.OwnerId.ShouldBe(second);
    }

    /// <summary>PRJ-S23: the owner must be someone who can manage projects.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S23")]
    public async Task Create_GivenAnOwnerWithoutManageAccess_IsRefused()
    {
        var admin = await PersonAsync(Admin);
        var developer = await PersonAsync(Developer);

        var failure = await Should.ThrowAsync<DomainException>(
            () => CreateAsync(admin, "DEV", "Developer owned", developer));

        failure.ErrorCode.ShouldBe(ErrorCodes.PrjOwnerNotAllowed);
    }

    /// <summary>PRJ-S24: a member who is not the owner may not edit; an outsider is told nothing.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S24")]
    public async Task Update_ByAMemberOrAnOutsider_IsRefused()
    {
        var owner = await PersonAsync(Manager);
        var member = await PersonAsync(Manager);
        var outsider = await PersonAsync(Manager);
        var project = await CreateAsync(owner, "EDIT", "Editable");
        await AddAsync(owner, project.Id, member);

        var forbidden = await Should.ThrowAsync<DomainException>(() => RenameAsync(member, project, "Mine now"));
        var hidden = await Should.ThrowAsync<DomainException>(() => RenameAsync(outsider, project, "Mine now"));

        forbidden.ErrorCode.ShouldBe(ErrorCodes.Forbidden);
        hidden.ErrorCode.ShouldBe(ErrorCodes.ResourceNotFound);
    }

    /// <summary>PRJ-S29: saving over somebody else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S29")]
    public async Task Update_GivenStaleVersion_IsRefused()
    {
        var owner = await PersonAsync(Manager);
        var project = await CreateAsync(owner, "STALE", "Stale");
        await RenameAsync(owner, project, "First change");

        var failure = await Should.ThrowAsync<DomainException>(() => RenameAsync(owner, project, "Second change"));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    /// <summary>PRJ-S37: the owner stays on the project.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S37")]
    public async Task Remove_TheOwner_IsRefused()
    {
        var owner = await PersonAsync(Manager);
        var project = await CreateAsync(owner, "KEEP", "Keep owner");

        var failure = await Should.ThrowAsync<DomainException>(
            () => MembersAsync(service => service.RemoveAsync(owner, project.Id, owner)));

        failure.ErrorCode.ShouldBe(ErrorCodes.PrjOwnerRemoval);
    }

    /// <summary>PRJ-S36: somebody added again starts a new period; the old one is kept.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S36")]
    public async Task Add_AFormerMember_StartsANewPeriod()
    {
        var owner = await PersonAsync(Manager);
        var developer = await PersonAsync(Developer);
        var project = await CreateAsync(owner, "BACK", "Coming back");
        await AddAsync(owner, project.Id, developer);
        await MembersAsync(service => service.RemoveAsync(owner, project.Id, developer));
        await AddAsync(owner, project.Id, developer);

        var periods = await RunAsync(context => context.ProjectMembers
            .CountAsync(entry => entry.ProjectId == project.Id && entry.EmployeeId == developer));

        periods.ShouldBe(2);
    }

    /// <summary>PRJ-S55: unarchiving puts back the status the project had.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S55")]
    public async Task Unarchive_RestoresTheEarlierStatus()
    {
        var owner = await PersonAsync(Manager);
        var project = await CreateAsync(owner, "ARCH", "Archive me");
        project = await MoveAsync(owner, project, "Active");
        project = await MoveAsync(owner, project, "OnHold");
        project = await MoveAsync(owner, project, "Archived");

        await LifecycleAsync(service => service.UnarchiveAsync(owner, project.Id, project.Version));

        (await GetAsync(owner, project.Id)).Status.ShouldBe("OnHold");
    }

    /// <summary>PRJ-S56: an archived project leaves the list but can still be opened, read only.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S56")]
    public async Task Archived_IsHiddenAndReadOnly()
    {
        var owner = await PersonAsync(Manager);
        var project = await CreateAsync(owner, "GONE", "Old work");
        project = await MoveAsync(owner, project, "Archived");

        var edit = await Should.ThrowAsync<DomainException>(() => RenameAsync(owner, project, "New name"));
        var add = await Should.ThrowAsync<DomainException>(() => AddAsync(owner, project.Id, owner));

        (await ListAsync(owner)).ShouldBeEmpty();
        (await GetAsync(owner, project.Id)).CanEdit.ShouldBeFalse();
        edit.ErrorCode.ShouldBe(ErrorCodes.PrjReadOnly);
        add.ErrorCode.ShouldBe(ErrorCodes.PrjReadOnly);
    }

    /// <summary>PRJ-S57: only the owner or an administrator changes the status.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S57")]
    public async Task Move_ByAManagerWhoDoesNotOwnIt_IsRefused()
    {
        var owner = await PersonAsync(Manager);
        var member = await PersonAsync(Manager);
        var project = await CreateAsync(owner, "OWNED", "Owned work");
        await AddAsync(owner, project.Id, member);

        var failure = await Should.ThrowAsync<DomainException>(() => MoveAsync(member, project, "Active"));

        failure.ErrorCode.ShouldBe(ErrorCodes.Forbidden);
    }

    /// <summary>PRJ-S58: a status change over somebody else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "PRJ-S58")]
    public async Task Move_GivenStaleVersion_IsRefused()
    {
        var owner = await PersonAsync(Manager);
        var project = await CreateAsync(owner, "RACE", "Race");
        await MoveAsync(owner, project, "Active");

        var failure = await Should.ThrowAsync<DomainException>(() => MoveAsync(owner, project, "Archived"));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    /// <summary>An archived name may be reused, after which the old project cannot come back under it.</summary>
    [Fact]
    public async Task Unarchive_GivenTheNameWasReused_IsRefused()
    {
        var owner = await PersonAsync(Manager);
        var project = await CreateAsync(owner, "FIRST", "Reused");
        project = await MoveAsync(owner, project, "Archived");
        await CreateAsync(owner, "SECOND", "Reused");

        var failure = await Should.ThrowAsync<DomainException>(
            () => LifecycleAsync(service => service.UnarchiveAsync(owner, project.Id, project.Version)));

        failure.ErrorCode.ShouldBe(ErrorCodes.PrjNameDuplicate);
    }

    private Task<bool> LifecycleAsync(Func<ProjectLifecycleService, Task> action) =>
        WithAccessAsync(async (context, access) =>
        {
            await action(new ProjectLifecycleService(context, access, TimeProvider.System));
            return true;
        });

    private Task<ProjectDetail> GetAsync(Guid caller, Guid projectId) =>
        ProjectsAsync(service => service.GetAsync(caller, projectId));

    private async Task<ProjectDetail> MoveAsync(Guid caller, ProjectDetail project, string status)
    {
        await LifecycleAsync(service => service.ChangeAsync(
            caller, project.Id, project.Version, new ProjectStatusChange(status, null)));
        return await GetAsync(caller, project.Id);
    }

    private async Task<T> RunAsync<T>(Func<WorkLensDbContext, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<WorkLensDbContext>());
    }

    private Task<T> WithAccessAsync<T>(Func<WorkLensDbContext, ProjectAccess, Task<T>> action) => RunAsync(async context =>
    {
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var permissions = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        var locks = new AccountAccess(context, permissions, TimeProvider.System);
        return await action(context, new ProjectAccess(context, _lookup, locks));
    });

    private Task<T> ProjectsAsync<T>(Func<ProjectService, Task<T>> action) =>
        WithAccessAsync((context, access) => action(new ProjectService(context, access, TimeProvider.System)));

    private Task<bool> MembersAsync(Func<ProjectMemberService, Task> action) =>
        WithAccessAsync(async (context, access) =>
        {
            await action(new ProjectMemberService(context, access, TimeProvider.System));
            return true;
        });

    private async Task<Guid> PersonAsync(string[] permissions)
    {
        var tag = Guid.NewGuid().ToString("N")[..12];
        var person = new Employee
        {
            EmployeeCode = tag.ToUpperInvariant(),
            Email = $"{tag}@worklens.test",
            DisplayName = tag,
            PasswordHash = "unused",
            JoinDate = new DateOnly(2026, 1, 1),
        };
        await RunAsync(context =>
        {
            context.Employees.Add(person);
            return context.SaveChangesAsync();
        });
        _lookup.Grant(person.Id, permissions);
        return person.Id;
    }

    private Task<int> ReportsToAsync(Guid employeeId, Guid managerId) => RunAsync(context =>
    {
        context.EmployeeManagerAssignments.Add(new EmployeeManagerAssignment
        {
            EmployeeId = employeeId,
            ManagerId = managerId,
            EffectiveFrom = new DateOnly(2026, 1, 1),
        });
        return context.SaveChangesAsync();
    });

    private static ProjectInput Input(string code, string name, Guid? ownerId) =>
        new(name, code, "Internal", null, new DateOnly(2026, 1, 5), null, null, ownerId);

    private Task<ProjectDetail> CreateAsync(Guid caller, string code, string name, Guid? ownerId = null) =>
        ProjectsAsync(service => service.CreateAsync(caller, Input(code, name, ownerId)));

    private Task<ProjectDetail> RenameAsync(Guid caller, ProjectDetail project, string name) =>
        ProjectsAsync(service => service.UpdateAsync(
            caller, project.Id, project.Version, Input(project.Code, name, null)));

    private async Task<IReadOnlyList<ProjectSummary>> ListAsync(Guid caller) =>
        (await ProjectsAsync(service => service.ListAsync(caller, new ProjectListQuery()))).Items;

    private Task<bool> AddAsync(Guid caller, Guid projectId, Guid employeeId) =>
        MembersAsync(service => service.AddAsync(caller, projectId, [employeeId]));

    private sealed class FakeLookup : IPermissionLookup
    {
        private readonly Dictionary<Guid, string[]> _granted = [];

        public void Grant(Guid employeeId, string[] permissions) => _granted[employeeId] = permissions;

        public Task<EmployeeAccessSnapshot?> GetAccessSnapshotAsync(
            Guid employeeId,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<EmployeeAccessSnapshot?>(new EmployeeAccessSnapshot
            {
                IsActive = true,
                PermissionVersion = 1,
                Permissions = new HashSet<string>(_granted.GetValueOrDefault(employeeId) ?? [], StringComparer.Ordinal),
            });

        public void InvalidateEmployee(Guid employeeId) => _granted.Remove(employeeId);
    }
}
