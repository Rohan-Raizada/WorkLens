using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkLens.Application.Authentication;
using WorkLens.Application.Security;
using WorkLens.Application.Settings;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Authentication;

/// <summary>Verifies the current password, applies the policy, ends every session and opens a new one.</summary>
public sealed class PasswordChangeService(
    WorkLensDbContext dbContext,
    IPasswordHasher passwordHasher,
    IAccessTokenGenerator accessTokenGenerator,
    TimeProvider timeProvider,
    IOptions<AuthOptions> options,
    ISettingsService settings) : IPasswordChangeService
{
    private const string NewPasswordField = "newPassword";

    public async Task<Result<SessionTokenOutcome<RefreshResponse>>> ChangeAsync(
        Guid employeeId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var employee = await dbContext.Employees
            .SingleOrDefaultAsync(existing => existing.Id == employeeId && existing.IsActive, cancellationToken);

        if (employee is null || employee.LockedOutUntilUtc > nowUtc)
        {
            return Failure(ErrorCodes.AuthRefreshInvalid);
        }

        if (!passwordHasher.VerifyPassword(request.CurrentPassword ?? string.Empty, employee.PasswordHash))
        {
            return await RecordWrongPasswordAsync(employee, nowUtc, cancellationToken);
        }

        var rules = PasswordRules.From(await settings.ValuesAsync(cancellationToken));
        EnsureAcceptable(request, employee, rules);
        await PasswordHistory.EnsureUnusedAsync(dbContext, passwordHasher, employee, request.NewPassword, cancellationToken);
        await PasswordHistory.RememberAsync(dbContext, employee, nowUtc, cancellationToken);
        ApplyNewPassword(employee, request.NewPassword);
        await RevokeAllSessionsAsync(employee.Id, nowUtc, cancellationToken);
        return await StartSessionAsync(employee, nowUtc, cancellationToken);
    }

    private static void EnsureAcceptable(ChangePasswordRequest request, Employee employee, PasswordRules rules)
    {
        var newPassword = request.NewPassword ?? string.Empty;
        if (string.Equals(newPassword, request.CurrentPassword, StringComparison.Ordinal))
        {
            throw new DomainException(ErrorCodes.AuthPasswordUnchanged);
        }

        var violations = PasswordPolicy.FindViolations(newPassword, employee.Email, employee.DisplayName, rules);
        if (violations.Count > 0)
        {
            throw DomainException.PasswordPolicy(NewPasswordField, violations);
        }
    }

    private void ApplyNewPassword(Employee employee, string newPassword)
    {
        employee.PasswordHash = passwordHasher.HashPassword(newPassword);
        employee.MustChangePassword = false;
        employee.FailedLoginCount = 0;
    }

    private async Task<Result<SessionTokenOutcome<RefreshResponse>>> RecordWrongPasswordAsync(
        Employee employee,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var isNowLocked = await FailedAttempts.RecordAsync(dbContext, employee.Id, nowUtc, options.Value, cancellationToken);
        if (isNowLocked)
        {
            await RevokeAllSessionsAsync(employee.Id, nowUtc, cancellationToken);
        }

        return Failure(isNowLocked ? ErrorCodes.AuthRefreshInvalid : ErrorCodes.AuthCurrentPasswordInvalid);
    }

    // A bulk update that runs at once: it cannot be blocked by a rotation, and if the save that
    // follows fails, the user is signed out rather than left with old sessions.
    private Task<int> RevokeAllSessionsAsync(Guid employeeId, DateTime nowUtc, CancellationToken cancellationToken) =>
        dbContext.RefreshTokens
            .Where(token => token.EmployeeId == employeeId && token.RevokedUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedUtc, nowUtc), cancellationToken);

    private async Task<Result<SessionTokenOutcome<RefreshResponse>>> StartSessionAsync(
        Employee employee,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var rawToken = RefreshTokenHashHelper.GenerateRawToken();
        var token = new RefreshToken
        {
            EmployeeId = employee.Id,
            FamilyId = Guid.CreateVersion7(),
            TokenHash = RefreshTokenHashHelper.HashToken(rawToken),
            CreatedUtc = nowUtc,
            ExpiresUtc = nowUtc.AddDays(options.Value.RefreshIdleDays),
        };
        dbContext.RefreshTokens.Add(token);
        await dbContext.SaveChangesAsync(cancellationToken);

        var payload = new RefreshResponse
        {
            AccessToken = accessTokenGenerator.GenerateAccessToken(BuildClaims(employee, token.FamilyId)),
            ExpiresIn = accessTokenGenerator.AccessTokenLifetimeSeconds,
        };
        return Result.Success(new SessionTokenOutcome<RefreshResponse>(payload, rawToken, token.ExpiresUtc));
    }

    private static AccessTokenClaims BuildClaims(Employee employee, Guid familyId) => new()
    {
        EmployeeId = employee.Id,
        SessionFamilyId = familyId,
        PermissionVersion = employee.PermissionVersion,
        MustChangePassword = employee.MustChangePassword,
    };

    private static Result<SessionTokenOutcome<RefreshResponse>> Failure(string errorCode)
    {
        var entry = ErrorCatalog.Resolve(errorCode);
        return Result.Failure<SessionTokenOutcome<RefreshResponse>>(new Error(entry.Code, entry.MessageKey));
    }
}
