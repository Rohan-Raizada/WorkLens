using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Employees;
using WorkLens.Application.Security;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;
using WorkLens.Shared.Paging;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class EmployeeSearchTests(TestDatabase database)
{
    /// <summary>EMP-S06: inactive people appear only when asked for.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S06")]
    public async Task List_ByStatus_SeparatesInactivePeople()
    {
        var tag = Guid.NewGuid().ToString("N")[..8];
        await AddAsync("Here " + tag, isActive: true);
        await AddAsync("Gone " + tag, isActive: false);

        (await NamesAsync(new EmployeeQuery(tag))).ShouldBe(["Here " + tag]);
        (await NamesAsync(new EmployeeQuery(tag, Status: "INACTIVE"))).ShouldBe(["Gone " + tag]);
    }

    /// <summary>EMP-S79: people can read their own record.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S79")]
    public async Task Profile_ReturnsTheCallersOwnRecord()
    {
        var id = await AddAsync("Own record", isActive: true);

        var profile = await ProfileAsync(service => service.GetAsync(id));

        profile.DisplayName.ShouldBe("Own record");
    }

    /// <summary>EMP-S89: saving over a newer profile is refused.</summary>
    [Fact]
    [Trait("Scenario", "EMP-S89")]
    public async Task Profile_GivenStaleVersion_IsRefused()
    {
        var id = await AddAsync("Stale profile", isActive: true);
        var before = await ProfileAsync(service => service.GetAsync(id));
        await ProfileAsync(service => service.UpdateAsync(id, before.Version, new ProfileChanges("Sam", null)));

        var failure = await Should.ThrowAsync<DomainException>(() => ProfileAsync(
            service => service.UpdateAsync(id, before.Version, new ProfileChanges("Max", null))));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    private async Task<Guid> AddAsync(string name, bool isActive)
    {
        var unique = Guid.NewGuid().ToString("N");
        var employee = new Employee
        {
            EmployeeCode = "S" + unique[..10],
            Email = unique + "@worklens.test",
            DisplayName = name,
            PasswordHash = "not-used",
            JoinDate = new DateOnly(2026, 1, 1),
            IsActive = isActive,
        };
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        context.Employees.Add(employee);
        await context.SaveChangesAsync();
        return employee.Id;
    }

    private async Task<IReadOnlyList<string>> NamesAsync(EmployeeQuery query)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        var access = new AccountAccess(context, lookup, TimeProvider.System);
        var service = new EmployeeService(context, access, hasher, TimeProvider.System);
        var page = await service.ListAsync(new PageRequest { Page = 1, PageSize = 25 }, query);
        return [.. page.Items.Select(item => item.DisplayName)];
    }

    private async Task<Profile> ProfileAsync(Func<ProfileService, Task<Profile>> action)
    {
        await using var scope = database.CreateScope();
        return await action(new ProfileService(scope.ServiceProvider.GetRequiredService<WorkLensDbContext>()));
    }
}
