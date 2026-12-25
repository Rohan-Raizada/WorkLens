using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Employees;
using WorkLens.Application.Security;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class EmployeeServiceTests(TestDatabase database)
{
    /// <summary>EMP-S16: a new account must change its temporary password, and no password is audited.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S16")]
    public async Task Create_MakesAnActiveAccountWithATemporaryPassword()
    {
        var created = await CreateAsync(await AdministratorIdAsync(), "new.starter@worklens.test", "developer");

        created.EmployeeCode.ShouldStartWith("EMP");
        await RunAsync(async (_, context, hasher) =>
        {
            var employee = await context.Employees.SingleAsync(entry => entry.Id == created.Id);
            employee.IsActive.ShouldBeTrue();
            employee.MustChangePassword.ShouldBeTrue();
            hasher.VerifyPassword(created.TemporaryPassword, employee.PasswordHash).ShouldBeTrue();
            var audit = await context.AuditLogEntries.Select(entry => entry.NewValuesJson).ToListAsync();
            audit.ShouldNotContain(json => json != null && json.Contains(created.TemporaryPassword, StringComparison.Ordinal));
            return true;
        });
    }

    /// <summary>EMP-S17: an email differing only by case is a duplicate.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S17")]
    public async Task Create_GivenDuplicateEmail_IsRefused()
    {
        var admin = await AdministratorIdAsync();
        await CreateAsync(admin, "twice@worklens.test", "developer");

        var failure = await Should.ThrowAsync<DomainException>(
            () => CreateAsync(admin, "TWICE@worklens.test", "developer"));

        failure.ErrorCode.ShouldBe(ErrorCodes.EmpEmailDuplicate);
    }

    /// <summary>EMP-S158: nobody can hand out a role that holds more than they do.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S158")]
    public async Task Create_GivingAWiderRoleThanOwn_IsRefused()
    {
        var reviewer = await CreateAsync(await AdministratorIdAsync(), "narrow@worklens.test", "reviewer");

        var failure = await Should.ThrowAsync<DomainException>(
            () => CreateAsync(reviewer.Id, "wider@worklens.test", "developer"));

        failure.ErrorCode.ShouldBe(ErrorCodes.RoleScopeExceedsCaller);
    }

    /// <summary>EMP-S152: a reset gives a new temporary password and clears a lockout.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S152")]
    public async Task ResetPassword_ReplacesThePasswordAndClearsTheLockout()
    {
        var admin = await AdministratorIdAsync();
        var created = await CreateAsync(admin, "forgetful@worklens.test", "developer");
        await RunAsync(async (_, context, _) =>
        {
            var employee = await context.Employees.SingleAsync(entry => entry.Id == created.Id);
            employee.MustChangePassword = false;
            employee.FailedLoginCount = 5;
            employee.LockedOutUntilUtc = DateTime.UtcNow.AddHours(1);
            return await context.SaveChangesAsync();
        });

        var reset = await RunAsync((service, _, _) => service.ResetPasswordAsync(admin, created.Id));

        string.Equals(reset.TemporaryPassword, created.TemporaryPassword, StringComparison.Ordinal).ShouldBeFalse();
        await RunAsync(async (_, context, hasher) =>
        {
            var employee = await context.Employees.SingleAsync(entry => entry.Id == created.Id);
            employee.MustChangePassword.ShouldBeTrue();
            employee.LockedOutUntilUtc.ShouldBeNull();
            hasher.VerifyPassword(reset.TemporaryPassword, employee.PasswordHash).ShouldBeTrue();
            return true;
        });
    }

    /// <summary>EMP-S153: your own password is changed on the password screen, not reset here.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S153")]
    public async Task ResetPassword_OnYourself_IsRefused()
    {
        var admin = await AdministratorIdAsync();

        var failure = await Should.ThrowAsync<DomainException>(
            () => RunAsync((service, _, _) => service.ResetPasswordAsync(admin, admin)));

        failure.ErrorCode.ShouldBe(ErrorCodes.EmpCannotResetSelf);
    }

    /// <summary>EMP-S159: a reset cannot be used to take over a more powerful account.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S159")]
    public async Task ResetPassword_OfAMorePowerfulAccount_IsRefused()
    {
        var admin = await AdministratorIdAsync();
        var reviewer = await CreateAsync(admin, "climber@worklens.test", "reviewer");

        var failure = await Should.ThrowAsync<DomainException>(
            () => RunAsync((service, _, _) => service.ResetPasswordAsync(reviewer.Id, admin)));

        failure.ErrorCode.ShouldBe(ErrorCodes.RoleScopeExceedsCaller);
    }

    /// <summary>EMP-S160: Admin/HR can onboard developers and managers, and reset their passwords.</summary>
    [Theory]
    [Trait("Scenario", "EMP-S160")]
    [InlineData("developer")]
    [InlineData("manager")]
    public async Task AdminHr_CanCreateAndResetWorkRoles(string roleCode)
    {
        var hr = await CreateAsync(await AdministratorIdAsync(), $"hr.{roleCode}@worklens.test", "admin-hr");

        var created = await CreateAsync(hr.Id, $"onboarded.{roleCode}@worklens.test", roleCode);
        var reset = await RunAsync((service, _, _) => service.ResetPasswordAsync(hr.Id, created.Id));

        reset.Id.ShouldBe(created.Id);
    }

    /// <summary>EMP-S161: the allowance covers everyday work only, never administrative access.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S161")]
    public async Task AdminHr_CannotCreateASystemAdministrator()
    {
        var hr = await CreateAsync(await AdministratorIdAsync(), "hr.limit@worklens.test", "admin-hr");

        var failure = await Should.ThrowAsync<DomainException>(
            () => CreateAsync(hr.Id, "would.be.admin@worklens.test", "system-administrator"));

        failure.ErrorCode.ShouldBe(ErrorCodes.RoleScopeExceedsCaller);
    }

    private async Task<T> RunAsync<T>(Func<EmployeeService, WorkLensDbContext, IPasswordHasher, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        return await action(new EmployeeService(context, new AccountAccess(context, lookup, TimeProvider.System), hasher, TimeProvider.System), context, hasher);
    }

    private Task<TemporaryCredential> CreateAsync(Guid caller, string email, string roleCode) =>
        RunAsync(async (service, context, _) =>
        {
            var role = await context.Roles.SingleAsync(entry => entry.Code == roleCode);
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            return await service.CreateAsync(caller, new("Asha", "Rao", email, today, [role.Id]));
        });

    private Task<Guid> AdministratorIdAsync() => RunAsync(async (_, context, _) =>
        (await context.Employees.SingleAsync(employee => employee.Email == TestDatabase.AdminEmail)).Id);
}
