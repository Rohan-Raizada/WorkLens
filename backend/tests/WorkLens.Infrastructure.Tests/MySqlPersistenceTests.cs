using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WorkLens.Domain.Constants;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Persistence;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class MySqlPersistenceTests(TestDatabase database)
{
    /// <summary>Seeding a second time adds nothing, and the protected role holds every permission once.</summary>
    [Fact]
    public async Task Seed_WhenRunAgain_DoesNotDuplicateAnything()
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var roleCount = await context.Roles.CountAsync();
        var grantCount = await context.RolePermissions.CountAsync();

        await database.SeedAsync();

        (await context.Roles.CountAsync()).ShouldBe(roleCount);
        (await context.RolePermissions.CountAsync()).ShouldBe(grantCount);
        (await context.Employees.CountAsync(employee => employee.Email == TestDatabase.AdminEmail)).ShouldBe(1);
        (await context.Permissions.CountAsync()).ShouldBe(PermissionCatalog.All.Count);
        (await context.RolePermissions.CountAsync(grant => grant.Role.IsSystemProtected))
            .ShouldBe(PermissionCatalog.All.Count);
    }

    /// <summary>Two live offices cannot share a code.</summary>
    [Fact]
    public async Task Save_GivenDuplicateCodeAmongLiveRows_Fails()
    {
        await AddOfficeAsync("DUPLICATE");

        await Should.ThrowAsync<DbUpdateException>(() => AddOfficeAsync("DUPLICATE"));
    }

    /// <summary>A soft-deleted office no longer reserves its code.</summary>
    [Fact]
    public async Task Save_GivenCodeOfSoftDeletedRow_Succeeds()
    {
        var officeId = await AddOfficeAsync("REUSED");
        await using (var scope = database.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
            var office = await context.Offices.SingleAsync(candidate => candidate.Id == officeId);
            office.MarkDeleted(deletedByUserId: null, DateTime.UtcNow);
            await context.SaveChangesAsync();
        }

        var replacementId = await AddOfficeAsync("REUSED");

        replacementId.ShouldNotBe(officeId);
    }

    /// <summary>The second of two people editing the same row is told the row has changed.</summary>
    [Fact]
    public async Task Save_GivenStaleCopy_ThrowsConcurrencyException()
    {
        var officeId = await AddOfficeAsync("STALE");
        await using var first = database.CreateScope();
        await using var second = database.CreateScope();
        var firstContext = first.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var secondContext = second.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var firstCopy = await firstContext.Offices.SingleAsync(office => office.Id == officeId);
        var secondCopy = await secondContext.Offices.SingleAsync(office => office.Id == officeId);

        firstCopy.Name = "Changed first";
        await firstContext.SaveChangesAsync();
        secondCopy.Name = "Changed second";

        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => secondContext.SaveChangesAsync());
    }

    private async Task<Guid> AddOfficeAsync(string code)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        // Closed, because new accounts in this shared database must otherwise name an office.
        var office = new Office { Code = code, Name = code, TimeZoneId = "Asia/Kolkata", IsActive = false };
        context.Offices.Add(office);
        await context.SaveChangesAsync();
        return office.Id;
    }
}
