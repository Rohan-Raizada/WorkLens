using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Employees;
using WorkLens.Application.Security;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class EmployeeAssignmentTests(TestDatabase database)
{
    /// <summary>EMP-S48: a new role replaces the old one, and two cannot be held at once.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S48")]
    public async Task SetRoles_ReplacesTheRolesHeld()
    {
        var person = await CreateAsync("roles.change@worklens.test");
        var developer = await RoleIdAsync("developer");
        var manager = await RoleIdAsync("manager");

        var changed = await SetRolesAsync(person, manager, manager);
        var back = await SetRolesAsync(changed, developer);
        var failure = await Should.ThrowAsync<DomainException>(() => SetRolesAsync(back, developer, manager));

        changed.RoleIds.ShouldBe([manager]);
        back.RoleIds.ShouldBe([developer]);
        failure.ErrorCode.ShouldBe(ErrorCodes.EmpOneRole);
    }

    /// <summary>EMP-S163: a one-person role cannot be given to a second active person.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S163")]
    public async Task SetRoles_GivenAFilledSingleRole_IsRefused()
    {
        var first = await CreateAsync("first.single@worklens.test");
        var second = await CreateAsync("second.single@worklens.test");
        var developer = await RoleIdAsync("developer");
        var manager = await RoleIdAsync("manager");
        await SetRolesAsync(first, manager);
        await SetSingleHolderAsync(manager, true);
        try
        {
            var failure = await Should.ThrowAsync<DomainException>(() => SetRolesAsync(second, manager));

            failure.ErrorCode.ShouldBe(ErrorCodes.EmpRoleTaken);
        }
        finally
        {
            await SetSingleHolderAsync(manager, false);
        }

        (await SetRolesAsync(second, developer)).RoleIds.ShouldBe([developer]);
    }

    private Task<int> SetSingleHolderAsync(Guid roleId, bool isSingle) => RunAsync((_, context) =>
        context.Roles.Where(role => role.Id == roleId)
            .ExecuteUpdateAsync(change => change.SetProperty(role => role.IsSingleHolder, isSingle)));

    /// <summary>EMP-S49: somebody must keep at least one role.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S49")]
    public async Task SetRoles_WithNone_IsRefused()
    {
        var person = await CreateAsync("no.roles@worklens.test");

        var failure = await Should.ThrowAsync<DomainException>(() => SetRolesAsync(person));

        failure.ErrorCode.ShouldBe(ErrorCodes.EmpRolesRequired);
    }

    /// <summary>EMP-S52: nobody changes their own roles.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S52")]
    public async Task SetRoles_OnYourself_IsRefused()
    {
        var admin = await AdministratorIdAsync();

        var failure = await Should.ThrowAsync<DomainException>(
            () => RunAsync((service, _) => service.SetRolesAsync(admin, admin, "any", [Guid.NewGuid()])));

        failure.ErrorCode.ShouldBe(ErrorCodes.EmpCannotChangeOwnRoles);
    }

    /// <summary>EMP-S53: a reporting line can never loop back on itself.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S53")]
    public async Task SetManager_ThatWouldLoop_IsRefused()
    {
        var top = await CreateAsync("loop.top@worklens.test");
        var middle = await CreateAsync("loop.middle@worklens.test");
        var bottom = await CreateAsync("loop.bottom@worklens.test");
        await SetManagerAsync(middle, top.Id);
        await SetManagerAsync(bottom, middle.Id);

        var failure = await Should.ThrowAsync<DomainException>(() => SetManagerAsync(top, bottom.Id));

        failure.ErrorCode.ShouldBe(ErrorCodes.EmpManagerCycle);
    }

    /// <summary>EMP-S54: a manager is somebody else who is active.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S54")]
    public async Task SetManager_ThatIsSelfOrMissing_IsRefused()
    {
        var person = await CreateAsync("bad.manager@worklens.test");

        var self = await Should.ThrowAsync<DomainException>(() => SetManagerAsync(person, person.Id));
        var missing = await Should.ThrowAsync<DomainException>(() => SetManagerAsync(person, Guid.NewGuid()));

        self.ErrorCode.ShouldBe(ErrorCodes.EmpManagerInvalid);
        missing.ErrorCode.ShouldBe(ErrorCodes.EmpManagerInvalid);
    }

    /// <summary>EMP-S55: the manager can be cleared, and the earlier line stays as history.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S55")]
    public async Task SetManager_ToNobody_KeepsTheHistory()
    {
        var boss = await CreateAsync("history.boss@worklens.test");
        var person = await CreateAsync("history.person@worklens.test");
        var managed = await SetManagerAsync(person, boss.Id);

        var cleared = await SetManagerAsync(managed, null);

        managed.ManagerId.ShouldBe(boss.Id);
        cleared.ManagerId.ShouldBeNull();
        var rows = await RunAsync((_, context) =>
            context.EmployeeManagerAssignments.CountAsync(row => row.EmployeeId == person.Id));
        rows.ShouldBe(1);
    }

    /// <summary>EMP-S59: an out-of-date change is refused and changes nothing.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S59")]
    public async Task SetRoles_GivenStaleVersion_ChangesNothing()
    {
        var person = await CreateAsync("stale.roles@worklens.test");
        var manager = await RoleIdAsync("manager");
        await SetRolesAsync(person, manager);

        var failure = await Should.ThrowAsync<DomainException>(
            async () => await SetRolesAsync(person, await RoleIdAsync("developer")));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
        (await GetAsync(person.Id)).RoleIds.ShouldBe([manager]);
    }

    /// <summary>EMP-S38: a manager with reports cannot be deactivated until they are moved.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S38")]
    public async Task Deactivate_GivenActiveReports_IsRefused()
    {
        var boss = await CreateAsync("leaving.boss@worklens.test");
        var report = await CreateAsync("left.behind@worklens.test");
        await SetManagerAsync(report, boss.Id);
        var admin = await AdministratorIdAsync();
        var current = await GetAsync(boss.Id);

        var failure = await Should.ThrowAsync<DomainException>(() => RunAsync((_, context, lifecycle) =>
            lifecycle.DeactivateAsync(admin, boss.Id, current.Version)));

        failure.ErrorCode.ShouldBe(ErrorCodes.EmpHasActiveReports);
    }

    private async Task<T> RunAsync<T>(
        Func<EmployeeAssignmentService, WorkLensDbContext, EmployeeLifecycleService, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        var access = new AccountAccess(context, lookup, TimeProvider.System);
        var lifecycle = new EmployeeLifecycleService(context, access, hasher, TimeProvider.System);
        var service = new EmployeeAssignmentService(context, access, lifecycle, TimeProvider.System);
        return await action(service, context, lifecycle);
    }

    private Task<T> RunAsync<T>(Func<EmployeeAssignmentService, WorkLensDbContext, Task<T>> action) =>
        RunAsync((service, context, _) => action(service, context));

    private Task<bool> RunAsync(Func<EmployeeAssignmentService, WorkLensDbContext, EmployeeLifecycleService, Task> action) =>
        RunAsync(async (service, context, lifecycle) =>
        {
            await action(service, context, lifecycle);
            return true;
        });

    private Task<EmployeeDetail> GetAsync(Guid id) => RunAsync((_, _, lifecycle) => lifecycle.GetAsync(id));

    private async Task<EmployeeDetail> SetRolesAsync(EmployeeDetail person, params Guid[] roleIds)
    {
        var admin = await AdministratorIdAsync();
        return await RunAsync((service, _) => service.SetRolesAsync(admin, person.Id, person.Version, roleIds));
    }

    private async Task<EmployeeDetail> SetManagerAsync(EmployeeDetail person, Guid? managerId)
    {
        var admin = await AdministratorIdAsync();
        var current = await GetAsync(person.Id);
        return await RunAsync((service, _) => service.SetManagerAsync(admin, person.Id, current.Version, managerId));
    }

    private Task<Guid> RoleIdAsync(string code) => RunAsync((_, context) =>
        context.Roles.Where(role => role.Code == code).Select(role => role.Id).SingleAsync());

    private Task<Guid> AdministratorIdAsync() => RunAsync((_, context) =>
        context.Employees.Where(employee => employee.Email == TestDatabase.AdminEmail)
            .Select(employee => employee.Id)
            .SingleAsync());

    private async Task<EmployeeDetail> CreateAsync(string email)
    {
        var developer = await RoleIdAsync("developer");
        var id = await RunAsync(async (_, context) =>
        {
            var employee = new Employee
            {
                EmployeeCode = $"A-{email[..email.IndexOf('@', StringComparison.Ordinal)]}",
                Email = email,
                DisplayName = "Test Person",
                PasswordHash = "not-used",
                JoinDate = new DateOnly(2026, 1, 1),
            };
            context.Employees.Add(employee);
            context.EmployeeRoles.Add(new EmployeeRole { EmployeeId = employee.Id, RoleId = developer });
            await context.SaveChangesAsync();
            return employee.Id;
        });
        return await GetAsync(id);
    }
}
