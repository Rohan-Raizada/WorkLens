using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkLens.Application.Authentication;
using WorkLens.Application.Security;
using WorkLens.Application.Settings;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Email;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Authentication;

/// <summary>Single-use links that live for half an hour; using one ends every session.</summary>
public sealed class PasswordResetService(
    WorkLensDbContext db,
    EmailOutbox mail,
    IPasswordHasher passwordHasher,
    ISettingsService settings,
    IOptions<EmailOptions> email,
    TimeProvider clock) : IPasswordResetService
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan BetweenMails = TimeSpan.FromMinutes(2);

    public async Task RequestAsync(ForgotPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var address = LoginInputValidator.NormalizeEmail(request.Email ?? string.Empty);
        var employee = await db.Employees.SingleOrDefaultAsync(person => person.Email == address && person.IsActive, cancellationToken);
        var now = clock.GetUtcNow().UtcDateTime;
        var since = now - BetweenMails;
        if (employee is null || await db.Set<PasswordResetToken>().AnyAsync(token => token.EmployeeId == employee.Id && token.CreatedUtc > since, cancellationToken))
        {
            return;
        }

        var raw = RefreshTokenHashHelper.GenerateRawToken();
        db.Set<PasswordResetToken>().Add(new PasswordResetToken
        {
            EmployeeId = employee.Id,
            TokenHash = RefreshTokenHashHelper.HashToken(raw),
            CreatedUtc = now,
            ExpiresUtc = now + Lifetime,
        });
        mail.Add(employee.Email, "WorkLens: reset your password",
            $"Choose a new password within {Lifetime.TotalMinutes:0} minutes:\n\n{email.Value.AppUrl}/reset-password#token={Uri.EscapeDataString(raw)}\n\nIf you did not ask for this, ignore this mail.");
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task ResetAsync(ResetPasswordRequest request, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var hash = RefreshTokenHashHelper.HashToken(request.Token ?? string.Empty);
        var found = await db.Set<PasswordResetToken>().SingleOrDefaultAsync(token => token.TokenHash == hash && token.UsedUtc == null && token.ExpiresUtc > now, cancellationToken);
        var employee = found is null ? null : await db.Employees.SingleOrDefaultAsync(person => person.Id == found.EmployeeId && person.IsActive, cancellationToken);
        if (employee is null)
        {
            throw new DomainException(ErrorCodes.AuthResetLinkInvalid);
        }

        var password = request.NewPassword ?? string.Empty;
        var rules = PasswordRules.From(await settings.ValuesAsync(cancellationToken));
        var violations = PasswordPolicy.FindViolations(password, employee.Email, employee.DisplayName, rules);
        if (violations.Count > 0)
        {
            throw DomainException.PasswordPolicy("newPassword", violations);
        }

        await PasswordHistory.EnsureUnusedAsync(db, passwordHasher, employee, password, cancellationToken);
        await PasswordHistory.RememberAsync(db, employee, now, cancellationToken);
        employee.PasswordHash = passwordHasher.HashPassword(password);
        employee.MustChangePassword = false;
        employee.FailedLoginCount = 0;
        employee.LockedOutUntilUtc = null;
        foreach (var token in await db.Set<PasswordResetToken>().Where(token => token.EmployeeId == employee.Id && token.UsedUtc == null).ToListAsync(cancellationToken))
        {
            token.UsedUtc = now;
        }

        await db.RefreshTokens.Where(token => token.EmployeeId == employee.Id && token.RevokedUtc == null)
            .ExecuteUpdateAsync(update => update.SetProperty(token => token.RevokedUtc, now), cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
    }
}
