using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Authentication;
using WorkLens.Application.Security;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Settings;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class PasswordChangeTests(TestDatabase database)
{
    private const string Temporary = "Temp-Pass-123!";
    private const string Replacement = "Fresh-Secret-456?";

    /// <summary>AUTH-S58: a successful change clears the forced flag and the new token is not restricted.</summary>
    [Fact]
    [Trait("Scenario", "AUTH-S58")]
    public async Task Change_GivenForcedUser_ClearsFlagAndEndsOtherSessions()
    {
        var employeeId = await AddEmployeeAsync("forced@worklens.test");
        var tokens = new CapturingTokenGenerator();

        var outcome = await ChangeAsync(employeeId, new(Temporary, Replacement), tokens);

        outcome.IsSuccess.ShouldBeTrue();
        tokens.LastClaims!.MustChangePassword.ShouldBeFalse();
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        (await context.Employees.SingleAsync(e => e.Id == employeeId)).MustChangePassword.ShouldBeFalse();
        var live = await context.RefreshTokens.Where(t => t.EmployeeId == employeeId && t.RevokedUtc == null).ToListAsync();
        live.Count.ShouldBe(1);
    }

    /// <summary>AUTH-S49: a wrong current password is refused and counts toward lockout.</summary>
    [Fact]
    [Trait("Scenario", "AUTH-S49")]
    public async Task Change_GivenWrongCurrentPassword_CountsTheFailure()
    {
        var employeeId = await AddEmployeeAsync("wrong@worklens.test");

        var outcome = await ChangeAsync(employeeId, new("Not-The-Password-1!", Replacement), new CapturingTokenGenerator());

        outcome.Error.Code.ShouldBe(ErrorCodes.AuthCurrentPasswordInvalid);
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        (await context.Employees.SingleAsync(e => e.Id == employeeId)).FailedLoginCount.ShouldBe(1);
    }

    /// <summary>AUTH-S50: wrong current passwords sent together are each counted, and the fifth locks the account.</summary>
    [Fact]
    [Trait("Scenario", "AUTH-S50")]
    public async Task Change_GivenParallelWrongPasswords_LocksAndEndsSessions()
    {
        var employeeId = await AddEmployeeAsync("burst@worklens.test");

        await Task.WhenAll(Enumerable.Range(0, 12)
            .Select(_ => ChangeAsync(employeeId, new("Not-The-Password-1!", Replacement), new CapturingTokenGenerator())));

        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var employee = await context.Employees.SingleAsync(e => e.Id == employeeId);
        employee.FailedLoginCount.ShouldBe(5);
        employee.LockedOutUntilUtc.ShouldNotBeNull();
        (await context.RefreshTokens.AnyAsync(t => t.EmployeeId == employeeId && t.RevokedUtc == null)).ShouldBeFalse();
    }

    /// <summary>AUTH-S57: the last five passwords are refused; the sixth oldest is accepted again.</summary>
    [Fact]
    [Trait("Scenario", "AUTH-S57")]
    public async Task Change_GivenAnEarlierPassword_RefusesOnlyTheLastFive()
    {
        var employeeId = await AddEmployeeAsync("history@worklens.test");
        var current = Temporary;
        for (var number = 1; number <= 4; number++)
        {
            current = await MoveToAsync(employeeId, current, $"Fresh-Secret-{number}00?");
        }

        var reused = await Should.ThrowAsync<DomainException>(() => MoveToAsync(employeeId, current, Temporary));
        reused.ErrorCode.ShouldBe(ErrorCodes.AuthPasswordReused);

        current = await MoveToAsync(employeeId, current, "Fresh-Secret-500?");
        await MoveToAsync(employeeId, current, Temporary);
    }

    private async Task<string> MoveToAsync(Guid employeeId, string from, string to)
    {
        var outcome = await ChangeAsync(employeeId, new(from, to), new CapturingTokenGenerator());
        outcome.IsSuccess.ShouldBeTrue();
        return to;
    }

    private async Task<Result<SessionTokenOutcome<RefreshResponse>>> ChangeAsync(
        Guid employeeId,
        ChangePasswordRequest request,
        IAccessTokenGenerator tokens)
    {
        await using var scope = database.CreateScope();
        var provider = scope.ServiceProvider;
        var context = provider.GetRequiredService<WorkLensDbContext>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        var service = new PasswordChangeService(
            context,
            provider.GetRequiredService<IPasswordHasher>(),
            tokens,
            TimeProvider.System,
            Options.Create(new AuthOptions()),
            new SettingsService(context, new AccountAccess(context, lookup, TimeProvider.System)));
        return await service.ChangeAsync(employeeId, request);
    }

    private async Task<Guid> AddEmployeeAsync(string email)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var employee = new Employee
        {
            EmployeeCode = email[..email.IndexOf('@', StringComparison.Ordinal)].ToUpperInvariant(),
            Email = email,
            DisplayName = "Test Person",
            PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().HashPassword(Temporary),
            JoinDate = new DateOnly(2026, 1, 1),
        };
        context.Employees.Add(employee);
        context.RefreshTokens.Add(new RefreshToken
        {
            EmployeeId = employee.Id,
            FamilyId = Guid.CreateVersion7(),
            TokenHash = Guid.NewGuid().ToString("N"),
            CreatedUtc = DateTime.UtcNow,
            ExpiresUtc = DateTime.UtcNow.AddDays(1),
        });
        await context.SaveChangesAsync();
        return employee.Id;
    }

    private sealed class CapturingTokenGenerator : IAccessTokenGenerator
    {
        public AccessTokenClaims? LastClaims { get; private set; }

        public int AccessTokenLifetimeSeconds => 900;

        public string GenerateAccessToken(AccessTokenClaims claims)
        {
            LastClaims = claims;
            return "access-token";
        }
    }
}
