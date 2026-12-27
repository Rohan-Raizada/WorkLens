using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WorkLens.Application.Security;
using WorkLens.Domain.Entities;

namespace WorkLens.Infrastructure.Persistence.Demo;

/// <summary>
/// Fills a developer's database with a made-up organisation that exercises every feature.
/// Runs only when Seed:DemoData is true. The data is added once; the demo password is applied on every start.
/// </summary>
public sealed class DemoDataSeeder(
    WorkLensDbContext db,
    IPasswordHasher passwords,
    IOptions<DatabaseSeedOptions> options,
    TimeProvider clock)
{
    public const int MinimumPasswordLength = 12;

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        var seed = options.Value;
        if (!seed.DemoData)
        {
            return;
        }

        if (seed.DemoPassword is not { Length: >= MinimumPasswordLength } password)
        {
            throw new InvalidOperationException($"Set Seed__DemoPassword to at least {MinimumPasswordLength} characters.");
        }

        var existing = await db.Employees.IgnoreQueryFilters()
            .Where(person => person.Email.EndsWith(DemoAccounts.Domain))
            .ToListAsync(cancellationToken);
        if (existing.Count > 0)
        {
            await AddMissingAsync(existing, password, cancellationToken);
            await DemoOrganisation.MarkLeadRolesAsync(db, cancellationToken);
            await DemoOrganisation.MarkOwnerRolesAsync(db, cancellationToken);
            await DemoOrganisation.MarkSingleRolesAsync(db, cancellationToken);
            await ApplyPasswordAsync(existing, password, cancellationToken);
            return;
        }

        // Everything or nothing; a caller's own transaction is reused.
        await using var own = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
        var data = NewContext();
        await DemoOrganisation.AddAsync(db, data, passwords.HashPassword(password), cancellationToken);
        DemoProject.Add(db, data);
        DemoTime.Add(db, data);
        DemoEvents.Add(db, data);
        await db.SaveChangesAsync(cancellationToken);
        await DemoProject.AgeAsync(db, data, cancellationToken);
        await DemoOrganisation.MarkLeadRolesAsync(db, cancellationToken);
        await DemoOrganisation.MarkOwnerRolesAsync(db, cancellationToken);
        await DemoOrganisation.MarkSingleRolesAsync(db, cancellationToken);
        if (own is not null)
        {
            await own.CommitAsync(cancellationToken);
        }
    }

    private DemoContext NewContext() =>
        new() { Today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime), NowUtc = clock.GetUtcNow().UtcDateTime };

    /// <summary>People added to the demo organisation later reach a database that already has it.</summary>
    private async Task AddMissingAsync(List<Employee> existing, string password, CancellationToken cancellationToken)
    {
        await using var own = db.Database.CurrentTransaction is null ? await db.Database.BeginTransactionAsync(cancellationToken) : null;
        await DemoOrganisation.AddMissingAsync(db, NewContext(), existing, passwords.HashPassword(password), cancellationToken);
        if (own is not null)
        {
            await own.CommitAsync(cancellationToken);
        }
    }

    /// <summary>A changed Seed:DemoPassword reaches the accounts that already exist, and clears any lockout.</summary>
    private async Task ApplyPasswordAsync(List<Employee> accounts, string password, CancellationToken cancellationToken)
    {
        foreach (var account in accounts.Where(account => !passwords.VerifyPassword(password, account.PasswordHash)))
        {
            account.PasswordHash = passwords.HashPassword(password);
            account.FailedLoginCount = 0;
            account.LockedOutUntilUtc = null;
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
