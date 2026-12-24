using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Authentication;
using WorkLens.Application.Security;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class SessionSecurityTests(TestDatabase database)
{
    private const string Correct = "Right-Secret-123!";
    private const string Mistyped = "Wrong-Secret-123!";

    private readonly AdjustableClock _clock = new();

    /// <summary>AUTH-S72: failures arriving together are each counted once, up to the lock.</summary>
    [Fact]
    [Trait("Scenario", "AUTH-S72")]
    public async Task Login_GivenParallelWrongPasswords_CountsToExactlyTheThreshold()
    {
        var email = await AddEmployeeAsync("parallel@worklens.test");

        var outcomes = await Task.WhenAll(Enumerable.Range(0, 12).Select(_ => LoginAsync(email, Mistyped)));

        outcomes.ShouldAllBe(outcome => outcome.Error.Code == ErrorCodes.AuthInvalidCredentials);
        var employee = await ReadEmployeeAsync(email);
        employee.FailedLoginCount.ShouldBe(5);
        employee.LockedOutUntilUtc.ShouldNotBeNull();
    }

    /// <summary>AUTH-S67: once a lock has expired the count starts again, so one typo does not relock.</summary>
    [Fact]
    [Trait("Scenario", "AUTH-S67")]
    public async Task Login_AfterLockExpires_RestartsTheCount()
    {
        var email = await AddEmployeeAsync("expired-lock@worklens.test");
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await LoginAsync(email, Mistyped);
        }

        _clock.Advance(TimeSpan.FromMinutes(16));
        await LoginAsync(email, Mistyped);

        var employee = await ReadEmployeeAsync(email);
        employee.FailedLoginCount.ShouldBe(1);
        employee.LockedOutUntilUtc.ShouldBeNull();
    }

    /// <summary>AUTH-S20: two requests that both read the token before either saved get one new token between them.</summary>
    [Fact]
    [Trait("Scenario", "AUTH-S20")]
    public async Task Refresh_GivenOverlappingUse_RotatesOnlyOnce()
    {
        var email = await AddEmployeeAsync("race@worklens.test");
        var token = (await LoginAsync(email, Correct)).Value.RefreshToken;
        await using var first = database.CreateScope();
        await using var second = database.CreateScope();

        // Each context holds the token as it was before either rotation, as overlapping requests would.
        await ReadTokensAsync(first.ServiceProvider);
        await ReadTokensAsync(second.ServiceProvider);
        var winner = await CreateService(first.ServiceProvider).RefreshAsync(token);
        var loser = await CreateService(second.ServiceProvider).RefreshAsync(token);

        winner.IsSuccess.ShouldBeTrue();
        loser.Error.Code.ShouldBe(ErrorCodes.AuthRefreshRace);
    }

    /// <summary>Signing out ends the session even when a refresh rotated the token meanwhile.</summary>
    [Fact]
    public async Task Logout_OverlappingARefresh_StillEndsTheSession()
    {
        var email = await AddEmployeeAsync("logout-race@worklens.test");
        var token = (await LoginAsync(email, Correct)).Value.RefreshToken;
        await using var signingOut = database.CreateScope();
        await ReadTokensAsync(signingOut.ServiceProvider);
        var rotated = (await RefreshAsync(token)).Value.RefreshToken;

        await CreateService(signingOut.ServiceProvider).LogoutAsync(token);

        (await RefreshAsync(rotated)).Error.Code.ShouldBe(ErrorCodes.AuthRefreshInvalid);
    }

    /// <summary>AUTH-S21: a session ends 30 days after sign-in however often it is refreshed.</summary>
    [Fact]
    [Trait("Scenario", "AUTH-S21")]
    public async Task Refresh_GivenSessionOlderThanThirtyDays_IsRefused()
    {
        var email = await AddEmployeeAsync("old-session@worklens.test");
        var signedInUtc = _clock.GetUtcNow().UtcDateTime;
        var session = (await LoginAsync(email, Correct)).Value;
        var token = session.RefreshToken;
        var expiresUtc = session.RefreshExpiresUtc;
        for (var rotation = 0; rotation < 4; rotation++)
        {
            _clock.Advance(TimeSpan.FromDays(6));
            var rotated = (await RefreshAsync(token)).Value;
            (token, expiresUtc) = (rotated.RefreshToken, rotated.RefreshExpiresUtc);
        }

        expiresUtc.ShouldBeLessThanOrEqualTo(signedInUtc.AddDays(30));
        _clock.Advance(TimeSpan.FromDays(6));
        (await RefreshAsync(token)).Error.Code.ShouldBe(ErrorCodes.AuthRefreshInvalid);
    }

    private async Task<Result<SessionTokenOutcome<LoginResponse>>> LoginAsync(string email, string password)
    {
        await using var scope = database.CreateScope();
        return await CreateService(scope.ServiceProvider).LoginAsync(new LoginRequest(email, password));
    }

    private async Task<Result<SessionTokenOutcome<RefreshResponse>>> RefreshAsync(string token)
    {
        await using var scope = database.CreateScope();
        return await CreateService(scope.ServiceProvider).RefreshAsync(token);
    }

    private static Task<List<RefreshToken>> ReadTokensAsync(IServiceProvider provider) =>
        provider.GetRequiredService<WorkLensDbContext>().RefreshTokens.Include(token => token.Employee).ToListAsync();

    private AuthenticationService CreateService(IServiceProvider provider) => new(
        provider.GetRequiredService<WorkLensDbContext>(),
        provider.GetRequiredService<IPasswordHasher>(),
        new StubTokenGenerator(),
        new NoPermissions(),
        _clock,
        Options.Create(new AuthOptions()));

    private async Task<string> AddEmployeeAsync(string email)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        context.Employees.Add(new Employee
        {
            EmployeeCode = email[..email.IndexOf('@', StringComparison.Ordinal)].ToUpperInvariant(),
            Email = email,
            DisplayName = "Test Person",
            PasswordHash = scope.ServiceProvider.GetRequiredService<IPasswordHasher>().HashPassword(Correct),
            JoinDate = new DateOnly(2026, 1, 1),
        });
        await context.SaveChangesAsync();
        return email;
    }

    private async Task<Employee> ReadEmployeeAsync(string email)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        return await context.Employees.AsNoTracking().SingleAsync(employee => employee.Email == email);
    }

    private sealed class AdjustableClock : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan by) => _now += by;
    }

    private sealed class StubTokenGenerator : IAccessTokenGenerator
    {
        public int AccessTokenLifetimeSeconds => 900;

        public string GenerateAccessToken(AccessTokenClaims claims) => "access-token";
    }

    private sealed class NoPermissions : IPermissionLookup
    {
        public Task<EmployeeAccessSnapshot?> GetAccessSnapshotAsync(Guid employeeId, CancellationToken cancellationToken = default) =>
            Task.FromResult<EmployeeAccessSnapshot?>(null);

        public void InvalidateEmployee(Guid employeeId)
        {
        }
    }
}
