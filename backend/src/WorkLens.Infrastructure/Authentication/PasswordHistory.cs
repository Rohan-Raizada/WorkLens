using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Security;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Authentication;

/// <summary>A person may not go back to any of their last five passwords, the current one included.</summary>
internal static class PasswordHistory
{
    private const int Earlier = 4;

    public static async Task EnsureUnusedAsync(WorkLensDbContext db, IPasswordHasher hasher, Employee employee, string password, CancellationToken cancellationToken)
    {
        var earlier = await Newest(db, employee.Id).Take(Earlier).Select(entry => entry.PasswordHash).ToListAsync(cancellationToken);
        if (earlier.Prepend(employee.PasswordHash).Any(hash => hasher.VerifyPassword(password, hash)))
        {
            throw new DomainException(ErrorCodes.AuthPasswordReused);
        }
    }

    /// <summary>Call before replacing the hash. The caller saves.</summary>
    public static async Task RememberAsync(WorkLensDbContext db, Employee employee, DateTime nowUtc, CancellationToken cancellationToken)
    {
        db.RemoveRange(await Newest(db, employee.Id).Skip(Earlier - 1).ToListAsync(cancellationToken));
        db.Add(new PreviousPassword { EmployeeId = employee.Id, PasswordHash = employee.PasswordHash, CreatedUtc = nowUtc });
    }

    private static IQueryable<PreviousPassword> Newest(WorkLensDbContext db, Guid employeeId) =>
        db.Set<PreviousPassword>().Where(entry => entry.EmployeeId == employeeId).OrderByDescending(entry => entry.CreatedUtc);
}
