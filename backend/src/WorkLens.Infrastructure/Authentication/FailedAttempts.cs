using Microsoft.EntityFrameworkCore;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Authentication;

/// <summary>
/// Counts wrong passwords in the database itself, so attempts arriving together cannot overwrite each other.
/// The first statement locks the employee row, which makes the three steps run one request at a time.
/// </summary>
internal static class FailedAttempts
{
    /// <summary>Returns true when the account is locked after this attempt.</summary>
    public static async Task<bool> RecordAsync(
        WorkLensDbContext dbContext,
        Guid employeeId,
        DateTime nowUtc,
        AuthOptions options,
        CancellationToken cancellationToken)
    {
        var employee = dbContext.Employees.Where(existing => existing.Id == employeeId);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // An expired lock starts a fresh count (AUTH-05).
        await employee.Where(existing => existing.LockedOutUntilUtc <= nowUtc).ExecuteUpdateAsync(
            update => update
                .SetProperty(existing => existing.FailedLoginCount, 0)
                .SetProperty(existing => existing.LockedOutUntilUtc, (DateTime?)null),
            cancellationToken);

        await employee.Where(existing => existing.LockedOutUntilUtc == null).ExecuteUpdateAsync(
            update => update.SetProperty(existing => existing.FailedLoginCount, existing => existing.FailedLoginCount + 1),
            cancellationToken);

        var lockedUntilUtc = nowUtc.AddMinutes(options.LockoutMinutes);
        await employee
            .Where(existing => existing.LockedOutUntilUtc == null && existing.FailedLoginCount >= options.MaxFailedLoginAttempts)
            .ExecuteUpdateAsync(
                update => update.SetProperty(existing => existing.LockedOutUntilUtc, lockedUntilUtc),
                cancellationToken);

        var isLocked = await employee.AnyAsync(existing => existing.LockedOutUntilUtc != null, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return isLocked;
    }
}
