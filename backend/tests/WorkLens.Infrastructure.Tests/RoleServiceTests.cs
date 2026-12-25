using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Roles;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Roles;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class RoleServiceTests(TestDatabase database)
{
    /// <summary>EMP-S110: a new database has the protected role and the editable starter roles.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S110")]
    public async Task Seed_CreatesStarterRolesBesideTheProtectedOne()
    {
        var roles = await RunAsync((service, _) => service.ListAsync());

        roles.Where(role => role.IsSystem).Select(role => role.Code).ShouldBe(["system-administrator"]);
        foreach (var starter in StarterRoles.All)
        {
            roles.ShouldContain(role => string.Equals(role.Code, starter.Code, StringComparison.Ordinal) && !role.IsSystem);
        }
    }

    /// <summary>EMP-S157: seeding again keeps an edited starter role and does not bring back a deleted one.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S157")]
    public async Task Seed_Again_KeepsEditsAndDeletions()
    {
        try
        {
            var admin = await AdministratorIdAsync();
            var reviewer = await FindAsync("reviewer");
            var manager = await FindAsync("manager");
            await RunAsync((service, _) => service.DeleteAsync(reviewer.Id, reviewer.Version));
            await RunAsync((service, _) => service.UpdateAsync(
                admin, manager.Id, manager.Version, new("Delivery Lead", "Renamed", [PermissionCatalog.TasksView])));

            await database.SeedAsync();

            var roles = await RunAsync((service, _) => service.ListAsync());
            roles.ShouldNotContain(role => string.Equals(role.Code, "reviewer", StringComparison.Ordinal));
            var renamed = roles.Single(role => string.Equals(role.Code, "manager", StringComparison.Ordinal));
            renamed.Name.ShouldBe("Delivery Lead");
            renamed.PermissionCount.ShouldBe(1);
        }
        finally
        {
            await RestoreStarterRolesAsync("reviewer", "manager");
        }
    }

    /// <summary>EMP-S111: a new role gets a code made from its name.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S111")]
    public async Task Create_GivesTheRoleACode()
    {
        var admin = await AdministratorIdAsync();

        var created = await CreateAsync(admin, "Team Lead", PermissionCatalog.TasksView);

        created.Code.ShouldBe("team-lead");
        created.PermissionCodes.ShouldBe([PermissionCatalog.TasksView]);
    }

    /// <summary>EMP-S112: names differing only by case or spaces are duplicates.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S112")]
    public async Task Create_GivenDuplicateName_IsRefused()
    {
        var admin = await AdministratorIdAsync();
        await CreateAsync(admin, "Quality Lead", PermissionCatalog.TasksView);

        var failure = await Should.ThrowAsync<DomainException>(
            () => CreateAsync(admin, "  quality LEAD ", PermissionCatalog.TasksView));

        failure.ErrorCode.ShouldBe(ErrorCodes.RoleNameDuplicate);
    }

    /// <summary>EMP-S118: nobody can grant a permission they do not hold.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S118")]
    public async Task Create_GrantingAnUnheldPermission_IsRefused()
    {
        var limited = await AddHolderAsync("limited@worklens.test", PermissionCatalog.RolesManage);

        var failure = await Should.ThrowAsync<DomainException>(
            () => CreateAsync(limited.EmployeeId, "Too Powerful", PermissionCatalog.AuditView));

        failure.ErrorCode.ShouldBe(ErrorCodes.RoleCannotGrantUnheld);
    }

    /// <summary>EMP-S120: the System Administrator role cannot be changed or deleted.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S120")]
    public async Task SystemRole_CannotBeChangedOrDeleted()
    {
        var admin = await AdministratorIdAsync();
        var system = await FindAsync("system-administrator");

        var update = await Should.ThrowAsync<DomainException>(() => RunAsync((service, _) => service.UpdateAsync(
            admin, system.Id, system.Version, new("Renamed", string.Empty, [PermissionCatalog.TasksView]))));
        var delete = await Should.ThrowAsync<DomainException>(
            () => RunAsync((service, _) => service.DeleteAsync(system.Id, system.Version)));

        update.ErrorCode.ShouldBe(ErrorCodes.RoleSystemProtected);
        delete.ErrorCode.ShouldBe(ErrorCodes.RoleSystemProtected);
    }

    /// <summary>EMP-S122: changing a role's permissions moves every holder to a new permission version.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S122")]
    public async Task Update_BumpsEveryHoldersPermissionVersion()
    {
        var admin = await AdministratorIdAsync();
        var holder = await AddHolderAsync("holder@worklens.test", PermissionCatalog.TasksView);
        var role = await RunAsync((service, _) => service.GetAsync(holder.RoleId));

        await RunAsync((service, _) => service.UpdateAsync(
            admin, role.Id, role.Version, new(role.Name, string.Empty, [PermissionCatalog.EventsView])));

        var version = await RunAsync(async (_, context) =>
            (await context.Employees.SingleAsync(employee => employee.Id == holder.EmployeeId)).PermissionVersion);
        version.ShouldBe(2);
    }

    /// <summary>EMP-S125: a role somebody holds cannot be deleted.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S125")]
    public async Task Delete_GivenHolders_IsRefused()
    {
        var holder = await AddHolderAsync("busy@worklens.test", PermissionCatalog.TasksView);
        var role = await RunAsync((service, _) => service.GetAsync(holder.RoleId));

        var failure = await Should.ThrowAsync<DomainException>(
            () => RunAsync((service, _) => service.DeleteAsync(role.Id, role.Version)));

        failure.ErrorCode.ShouldBe(ErrorCodes.RoleInUse);
    }

    /// <summary>EMP-S126: a deleted role's name can be used again.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S126")]
    public async Task Delete_FreesTheName()
    {
        var admin = await AdministratorIdAsync();
        var role = await CreateAsync(admin, "Temporary Crew", PermissionCatalog.TasksView);

        await RunAsync((service, _) => service.DeleteAsync(role.Id, role.Version));

        var again = await CreateAsync(admin, "Temporary Crew", PermissionCatalog.TasksView);
        again.Id.ShouldNotBe(role.Id);
    }

    /// <summary>EMP-S127: the last active person able to manage roles cannot remove that ability.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S127")]
    public async Task Update_RemovingTheLastRoleManager_IsRefused()
    {
        var holder = await AddHolderAsync("sole@worklens.test", PermissionCatalog.RolesManage, PermissionCatalog.TasksView);
        var role = await RunAsync((service, _) => service.GetAsync(holder.RoleId));
        var others = await SetOtherRoleManagersActiveAsync([holder.EmployeeId], isActive: false);

        try
        {
            var failure = await Should.ThrowAsync<DomainException>(() => RunAsync((service, _) => service.UpdateAsync(
                holder.EmployeeId, role.Id, role.Version, new(role.Name, string.Empty, [PermissionCatalog.TasksView]))));

            failure.ErrorCode.ShouldBe(ErrorCodes.RoleLastRoleManager);
            (await RunAsync((service, _) => service.GetAsync(role.Id))).PermissionCodes
                .Contains(PermissionCatalog.RolesManage, StringComparer.Ordinal).ShouldBeTrue();
        }
        finally
        {
            await SetActiveAsync(others, isActive: true);
        }
    }

    /// <summary>EMP-S130: saving over someone else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S130")]
    public async Task Update_GivenStaleVersion_IsRefused()
    {
        var admin = await AdministratorIdAsync();
        var role = await CreateAsync(admin, "Contested Role", PermissionCatalog.TasksView);
        var input = new RoleInput("Contested Role", "First", [PermissionCatalog.TasksView]);
        await RunAsync((service, _) => service.UpdateAsync(admin, role.Id, role.Version, input));

        var failure = await Should.ThrowAsync<DomainException>(
            () => RunAsync((service, _) => service.UpdateAsync(admin, role.Id, role.Version, input)));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    /// <summary>EMP-S128: two role managers removing each other at once cannot both succeed.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S128")]
    public async Task Update_ConcurrentRemovalOfEachOther_LetsOnlyOneThrough()
    {
        var first = await AddHolderAsync("first@worklens.test", PermissionCatalog.RolesManage, PermissionCatalog.TasksView);
        var second = await AddHolderAsync("second@worklens.test", PermissionCatalog.RolesManage, PermissionCatalog.TasksView);
        var others = await SetOtherRoleManagersActiveAsync([first.EmployeeId, second.EmployeeId], isActive: false);

        try
        {
            var outcomes = await Task.WhenAll(
                Record.ExceptionAsync(() => RemoveRoleManagementAsync(first.EmployeeId, second.RoleId)),
                Record.ExceptionAsync(() => RemoveRoleManagementAsync(second.EmployeeId, first.RoleId)));

            outcomes.Count(failure => failure is null).ShouldBe(1);
        }
        finally
        {
            await SetActiveAsync(others, isActive: true);
        }
    }

    private async Task RemoveRoleManagementAsync(Guid caller, Guid roleId)
    {
        var role = await RunAsync((service, _) => service.GetAsync(roleId));
        await RunAsync((service, _) => service.UpdateAsync(
            caller, role.Id, role.Version, new(role.Name, string.Empty, [PermissionCatalog.TasksView])));
    }

    private async Task RestoreStarterRolesAsync(params string[] codes)
    {
        await RunAsync(async (_, context) =>
        {
            var changed = context.Roles.IgnoreQueryFilters().Where(role => codes.Contains(role.Code));
            await context.RolePermissions.Where(grant => changed.Any(role => role.Id == grant.RoleId)).ExecuteDeleteAsync();
            await changed.ExecuteDeleteAsync();
        });
        await database.SeedAsync();
    }

    private async Task<T> RunAsync<T>(Func<RoleService, WorkLensDbContext, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        return await action(new RoleService(context, lookup, TimeProvider.System), context);
    }

    private Task<bool> RunAsync(Func<RoleService, WorkLensDbContext, Task> action) =>
        RunAsync(async (service, context) =>
        {
            await action(service, context);
            return true;
        });

    private Task<RoleDetail> CreateAsync(Guid caller, string name, params string[] permissions) =>
        RunAsync((service, _) => service.CreateAsync(caller, new(name, string.Empty, permissions)));

    private async Task<RoleDetail> FindAsync(string code)
    {
        var roles = await RunAsync((service, _) => service.ListAsync());
        return await RunAsync((service, _) => service.GetAsync(roles.Single(role => string.Equals(role.Code, code, StringComparison.Ordinal)).Id));
    }

    private Task<Guid> AdministratorIdAsync() => RunAsync(async (_, context) =>
        (await context.Employees.SingleAsync(employee => employee.Email == TestDatabase.AdminEmail)).Id);

    private Task<(Guid EmployeeId, Guid RoleId)> AddHolderAsync(string email, params string[] permissions) =>
        RunAsync(async (_, context) =>
        {
            var name = email[..email.IndexOf('@', StringComparison.Ordinal)];
            var role = new Role { Name = $"Role of {name}", Code = $"role-of-{name}" };
            var grants = await context.Permissions.Where(entry => permissions.Contains(entry.Code)).ToListAsync();
            context.Roles.Add(role);
            context.RolePermissions.AddRange(
                grants.Select(grant => new RolePermissionGrant { RoleId = role.Id, PermissionId = grant.Id }));
            var employee = new Employee
            {
                EmployeeCode = name.ToUpperInvariant(),
                Email = email,
                DisplayName = name,
                PasswordHash = "not-used",
                JoinDate = new DateOnly(2026, 1, 1),
            };
            context.Employees.Add(employee);
            context.EmployeeRoles.Add(new EmployeeRole { EmployeeId = employee.Id, RoleId = role.Id });
            await context.SaveChangesAsync();
            return (employee.Id, role.Id);
        });

    private Task<List<Guid>> SetOtherRoleManagersActiveAsync(Guid[] keep, bool isActive) =>
        RunAsync(async (_, context) =>
        {
            var others = await context.Employees
                .Where(employee => !keep.Contains(employee.Id) && employee.IsActive && employee.EmployeeRoles.Any(held =>
                    held.Role.RolePermissions.Any(grant => grant.Permission.Code == PermissionCatalog.RolesManage)))
                .ToListAsync();
            others.ForEach(employee => employee.IsActive = isActive);
            await context.SaveChangesAsync();
            return others.ConvertAll(employee => employee.Id);
        });

    private Task<bool> SetActiveAsync(List<Guid> employees, bool isActive) =>
        RunAsync(async (_, context) =>
        {
            var found = await context.Employees.Where(employee => employees.Contains(employee.Id)).ToListAsync();
            found.ForEach(employee => employee.IsActive = isActive);
            await context.SaveChangesAsync();
        });
}
