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
public class EmployeeLifecycleTests(TestDatabase database)
{
    /// <summary>EMP-S32: an edit saves the new details and gives a new version.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S32")]
    public async Task Update_SavesTheDetailsAndChangesTheVersion()
    {
        var admin = await AdministratorIdAsync();
        var person = await CreateAsync("edit.me@worklens.test", "developer");

        var saved = await UpdateAsync(admin, person, person.Email);

        saved.DisplayName.ShouldBe("Edited Name");
        string.Equals(saved.Version, person.Version, StringComparison.Ordinal).ShouldBeFalse();
    }

    /// <summary>EMP-S33: saving over someone else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S33")]
    public async Task Update_GivenStaleVersion_IsRefused()
    {
        var admin = await AdministratorIdAsync();
        var person = await CreateAsync("stale@worklens.test", "developer");
        await UpdateAsync(admin, person, person.Email);

        var failure = await Should.ThrowAsync<DomainException>(() => UpdateAsync(admin, person, person.Email));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    /// <summary>EMP-S35: a new email must be free, and changing it ends the person's sessions.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S35")]
    public async Task Update_OfTheEmail_ChecksItIsFreeAndEndsSessions()
    {
        var admin = await AdministratorIdAsync();
        var person = await CreateAsync("moving@worklens.test", "developer");
        await CreateAsync("occupied@worklens.test", "developer");
        await AddSessionAsync(person.Id);

        var failure = await Should.ThrowAsync<DomainException>(
            () => UpdateAsync(admin, person, "occupied@worklens.test"));
        await UpdateAsync(admin, person, "moved@worklens.test");

        failure.ErrorCode.ShouldBe(ErrorCodes.EmpEmailDuplicate);
        (await OpenSessionsAsync(person.Id)).ShouldBe(0);
    }

    /// <summary>EMP-S36: nobody can deactivate their own account.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S36")]
    public async Task Deactivate_Yourself_IsRefused()
    {
        var admin = await AdministratorIdAsync();
        var self = await RunAsync((service, _) => service.GetAsync(admin));

        var failure = await Should.ThrowAsync<DomainException>(
            () => RunAsync((service, _) => service.DeactivateAsync(admin, admin, self.Version)));

        failure.ErrorCode.ShouldBe(ErrorCodes.EmpCannotDeactivateSelf);
    }

    /// <summary>EMP-S40: a deactivated person is inactive and signed out.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S40")]
    public async Task Deactivate_EndsSessions()
    {
        var admin = await AdministratorIdAsync();
        var person = await CreateAsync("leaver@worklens.test", "developer");
        await AddSessionAsync(person.Id);

        await RunAsync((service, _) => service.DeactivateAsync(admin, person.Id, person.Version));

        (await RunAsync((service, _) => service.GetAsync(person.Id))).IsActive.ShouldBeFalse();
        (await OpenSessionsAsync(person.Id)).ShouldBe(0);
    }

    /// <summary>EMP-S43: reactivating gives a new temporary password, and only works on an inactive account.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S43")]
    public async Task Reactivate_GivesANewTemporaryPassword()
    {
        var admin = await AdministratorIdAsync();
        var person = await CreateAsync("returner@worklens.test", "developer");
        await RunAsync((service, _) => service.DeactivateAsync(admin, person.Id, person.Version));

        var credential = await RunAsync((service, _) => service.ReactivateAsync(admin, person.Id));
        var again = await Should.ThrowAsync<DomainException>(
            () => RunAsync((service, _) => service.ReactivateAsync(admin, person.Id)));

        credential.TemporaryPassword.ShouldNotBeNullOrEmpty();
        again.ErrorCode.ShouldBe(ErrorCodes.EmpNotInactive);
    }

    /// <summary>EMP-S162: an account with more access than the caller cannot be edited or deactivated.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S162")]
    public async Task ChangingAMorePowerfulAccount_IsRefused()
    {
        var hr = await CreateAsync("hr.lifecycle@worklens.test", "admin-hr");
        var admin = await RunAsync(async (service, context) =>
            await service.GetAsync(await AdminIdAsync(context)));

        var edit = await Should.ThrowAsync<DomainException>(() => UpdateAsync(hr.Id, admin, "stolen@worklens.test"));
        var deactivate = await Should.ThrowAsync<DomainException>(
            () => RunAsync((service, _) => service.DeactivateAsync(hr.Id, admin.Id, admin.Version)));

        edit.ErrorCode.ShouldBe(ErrorCodes.RoleScopeExceedsCaller);
        deactivate.ErrorCode.ShouldBe(ErrorCodes.RoleScopeExceedsCaller);
    }

    private async Task<T> RunAsync<T>(Func<EmployeeLifecycleService, WorkLensDbContext, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        var access = new AccountAccess(context, lookup, TimeProvider.System);
        return await action(new EmployeeLifecycleService(context, access, hasher, TimeProvider.System), context);
    }

    private Task<bool> RunAsync(Func<EmployeeLifecycleService, WorkLensDbContext, Task> action) =>
        RunAsync(async (service, context) =>
        {
            await action(service, context);
            return true;
        });

    private Task<EmployeeDetail> UpdateAsync(Guid caller, EmployeeDetail person, string email) =>
        RunAsync((service, _) => service.UpdateAsync(
            caller, person.Id, person.Version, new("Edited Name", email, person.JoiningDate)));

    private Task<EmployeeDetail> CreateAsync(string email, string roleCode) =>
        RunAsync(async (service, context) =>
        {
            var role = await context.Roles.SingleAsync(entry => entry.Code == roleCode);
            var employee = new Employee
            {
                EmployeeCode = $"T-{email[..email.IndexOf('@', StringComparison.Ordinal)]}",
                Email = email,
                DisplayName = "Test Person",
                PasswordHash = "not-used",
                JoinDate = new DateOnly(2026, 1, 1),
            };
            context.Employees.Add(employee);
            context.EmployeeRoles.Add(new EmployeeRole { EmployeeId = employee.Id, RoleId = role.Id });
            await context.SaveChangesAsync();
            return await service.GetAsync(employee.Id);
        });

    private static Task<Guid> AdminIdAsync(WorkLensDbContext context) =>
        context.Employees.Where(employee => employee.Email == TestDatabase.AdminEmail)
            .Select(employee => employee.Id)
            .SingleAsync();

    private Task<Guid> AdministratorIdAsync() => RunAsync((_, context) => AdminIdAsync(context));

    private Task<bool> AddSessionAsync(Guid employeeId) => RunAsync(async (_, context) =>
    {
        context.RefreshTokens.Add(new RefreshToken
        {
            EmployeeId = employeeId,
            FamilyId = Guid.NewGuid(),
            CreatedUtc = DateTime.UtcNow,
            TokenHash = Guid.NewGuid().ToString("N"),
            ExpiresUtc = DateTime.UtcNow.AddDays(1),
        });
        await context.SaveChangesAsync();
    });

    private Task<int> OpenSessionsAsync(Guid employeeId) => RunAsync((_, context) =>
        context.RefreshTokens.CountAsync(token => token.EmployeeId == employeeId && token.RevokedUtc == null));
}
