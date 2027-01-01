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
using WorkLens.Infrastructure.Persistence.Demo;
using WorkLens.Infrastructure.Projects;
using WorkLens.Infrastructure.Work;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public sealed class DemoDataSeederTests(TestDatabase database)
{
    [Fact]
    public async Task Seed_GivenDemoDataIsOn_AddsTheOrganisationOnceAndAppliesANewPassword()
    {
        await using var scope = database.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var options = new DatabaseSeedOptions { DemoData = true, DemoPassword = $"Aa1!{Guid.NewGuid():N}" };
        var seeder = new DemoDataSeeder(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>(), Options.Create(options), TimeProvider.System);

        // Rolled back at the end, so other tests never see the demo data.
        await using var transaction = await db.Database.BeginTransactionAsync();
        await seeder.SeedAsync();
        await seeder.SeedAsync();

        (await db.Employees.CountAsync(person => person.Email.EndsWith(DemoAccounts.Domain))).ShouldBe(21);
        (await db.Set<WorkTask>().CountAsync()).ShouldBeGreaterThanOrEqualTo(14);
        (await db.Set<WorkLog>().AnyAsync()).ShouldBeTrue();
        (await db.Set<Timesheet>().AnyAsync(sheet => sheet.Status == "SUBMITTED")).ShouldBeTrue();
        (await db.Set<CompanyEvent>().CountAsync()).ShouldBeGreaterThanOrEqualTo(6);
        (await db.Set<Notification>().AnyAsync(entry => entry.EmailedUtc == null)).ShouldBeFalse();

        // Decisions follow the reporting line, never team membership or leadership.
        var ids = await db.Employees.Where(person => person.Email.EndsWith(DemoAccounts.Domain))
            .ToDictionaryAsync(person => person.Email.Split('@')[0], person => person.Id, StringComparer.Ordinal);
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var approvals = new EmployeeScope(db, new PermissionLookup(db, cache, Options.Create(new AuthOptions())));
        // Only the person they report to decides, not everyone further up.
        (await approvals.ApprovableIdsAsync(ids["tech.lead"])).ShouldContain(ids["dev.one"]);
        foreach (var above in new[] { "ceo", "cto", "senior.pm", "pm", "senior.architect", "architect" })
        {
            (await approvals.ApprovableIdsAsync(ids[above])).ShouldNotContain(ids["dev.one"]);
        }

        (await approvals.ApprovableIdsAsync(ids["tech.lead"])).ShouldNotContain(ids["pm"]);
        (await approvals.ApprovableIdsAsync(ids["dev.one"])).ShouldBeEmpty();

        // HR decides for those nobody above can, not for people who have their own managers.
        var partner = await approvals.ApprovableIdsAsync(ids["hr.partner"]);
        partner.ShouldContain(ids["ceo"]);
        partner.ShouldNotContain(ids["hr.head"]);
        partner.ShouldNotContain(ids["dev.one"]);
        (await approvals.ApprovableIdsAsync(ids["cto"])).ShouldContain(ids["senior.pm"]);

        await AssertWhoIsCountedAsync(db, ids);

        await AssertWhoCanOwnProjectsAsync(db, ids);

        // Someone missing from an older seed is added, with their place in the reporting line.
        await db.Employees.Where(person => person.Id == ids["qa"]).ExecuteUpdateAsync(set => set
            .SetProperty(person => person.Email, "left@example.test")
            .SetProperty(person => person.EmployeeCode, "LEFT-1"));
        db.ChangeTracker.Clear();
        await seeder.SeedAsync();
        var added = await db.Employees.SingleAsync(person => person.Email == "qa" + DemoAccounts.Domain);
        (await approvals.ApprovableIdsAsync(ids["senior.qa"])).ShouldContain(added.Id);

        options.DemoPassword = $"Bb2!{Guid.NewGuid():N}";
        await seeder.SeedAsync();

        var account = await db.Employees.FirstAsync(person => person.Email == "pm" + DemoAccounts.Domain);
        scope.ServiceProvider.GetRequiredService<IPasswordHasher>().VerifyPassword(options.DemoPassword, account.PasswordHash).ShouldBeTrue();
        await transaction.RollbackAsync();
    }

    private static async Task AssertWhoIsCountedAsync(WorkLensDbContext db, Dictionary<string, Guid> ids)
    {
        // Leads and above have no leave balance or comp-off; everyone else does.
        foreach (var (login, counted) in new[] { ("tech.lead", false), ("architect", false), ("ceo", false), ("senior.dev", true), ("senior.qa", true), ("hr.head", true) })
        {
            (await LeaveCounting.IsCountedAsync(db, ids[login])).ShouldBe(counted, login);
        }

        // HR logs its own time like other employees.
        (await WorkTracking.AppliesAsync(db, ids["hr.head"])).ShouldBeTrue();
        (await WorkTracking.AppliesAsync(db, ids["dev.one"])).ShouldBeTrue();
    }

    /// <summary>Only managers and above can be picked to own a project.</summary>
    private static async Task AssertWhoCanOwnProjectsAsync(WorkLensDbContext db, Dictionary<string, Guid> ids)
    {
        // Picking an owner only reads roles, so the other collaborators are not needed.
        var access = new ProjectAccess(db, null!, null!);
        (await access.MayBeChosenAsync(ids["pm"], default)).ShouldBeTrue();
        (await access.MayBeChosenAsync(ids["tech.lead"], default)).ShouldBeFalse();
        (await access.MayBeChosenAsync(ids["hr.head"], default)).ShouldBeFalse();
    }
}
