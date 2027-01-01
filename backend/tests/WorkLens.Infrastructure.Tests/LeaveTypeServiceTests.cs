using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.BlockerTypes;
using WorkLens.Application.LeaveTypes;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.BlockerTypes;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.LeaveTypes;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class LeaveTypeServiceTests(TestDatabase database) : IAsyncLifetime
{
    private static readonly int Year = DateTime.UtcNow.Year;

    private static readonly LeaveTypeInput CompOff =
        new("COMP_OFF", "Comp-off", "CompOff", true, true, true, false, null, 0, null, null);

    public Task InitializeAsync() => RunAsync(async (context, _) =>
    {
        await context.LeaveTypeEntitlements.ExecuteDeleteAsync();
        await context.LeaveTypes.ExecuteDeleteAsync();
        return await context.BlockerTypes.ExecuteDeleteAsync();
    });

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>CFG-S64: a fresh install has no leave types.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S64")]
    public async Task List_OnAFreshInstall_IsEmpty() =>
        (await LeaveAsync(service => service.ListAsync())).ShouldBeEmpty();

    /// <summary>A change for next year leaves this year's entitlement alone.</summary>
    [Fact]
    public async Task Update_ForNextYear_KeepsThisYearsEntitlement()
    {
        var type = await LeaveAsync(service => service.CreateAsync(Casual(12m, Year)));

        var saved = await LeaveAsync(service => service.UpdateAsync(type.Id, type.Version, Casual(14m, Year + 1)));

        saved.Entitlements.ShouldBe([new LeaveEntitlement(Year, 12m), new LeaveEntitlement(Year + 1, 14m)]);
    }

    /// <summary>CFG-S67: there is only one active comp-off type.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S67")]
    public async Task Create_ASecondCompOff_IsRefused()
    {
        await LeaveAsync(service => service.CreateAsync(CompOff));

        var failure = await Should.ThrowAsync<DomainException>(() => LeaveAsync(
            service => service.CreateAsync(CompOff with { Code = "COMP2", Name = "Second" })));

        failure.ErrorCode.ShouldBe(ErrorCodes.LeaveTypeCompOffExists);
    }

    /// <summary>CFG-S74: saving a leave type over somebody else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S74")]
    public async Task Update_GivenStaleVersion_IsRefused()
    {
        var type = await LeaveAsync(service => service.CreateAsync(Casual(12m, Year)));
        await LeaveAsync(service => service.UpdateAsync(type.Id, type.Version, Casual(13m, Year)));

        var failure = await Should.ThrowAsync<DomainException>(
            () => LeaveAsync(service => service.SetActiveAsync(type.Id, type.Version, isActive: false)));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    /// <summary>CFG-S83: a reorder has to name every type, or nothing moves.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S83")]
    public async Task Reorder_GivenAMissingId_ChangesNothing()
    {
        var first = await BlockerAsync(service => service.CreateAsync(new BlockerTypeInput("ACCESS", "Access")));
        var second = await BlockerAsync(service => service.CreateAsync(new BlockerTypeInput("ENV", "Environment")));

        var failure = await Should.ThrowAsync<DomainException>(
            () => BlockerAsync(service => service.ReorderAsync([second.Id])));

        failure.ErrorCode.ShouldBe(ErrorCodes.ReorderSetMismatch);
        (await BlockerAsync(service => service.ListAsync())).Select(type => type.Id).ShouldBe([first.Id, second.Id]);
    }

    /// <summary>CFG-S86: saving a blocker type over somebody else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S86")]
    public async Task Update_GivenStaleBlockerVersion_IsRefused()
    {
        var type = await BlockerAsync(service => service.CreateAsync(new BlockerTypeInput("ACCESS", "Access")));
        await BlockerAsync(service => service.UpdateAsync(type.Id, type.Version, new("ACCESS", "Access rights")));

        var failure = await Should.ThrowAsync<DomainException>(
            () => BlockerAsync(service => service.UpdateAsync(type.Id, type.Version, new("ACCESS", "Again"))));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    private static LeaveTypeInput Casual(decimal days, int year) =>
        new("CASUAL", "Casual", "Standard", true, true, true, false, null, 0, days, year);

    private async Task<T> RunAsync<T>(Func<WorkLensDbContext, AccountAccess, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var permissions = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        return await action(context, new AccountAccess(context, permissions, TimeProvider.System));
    }

    private Task<T> LeaveAsync<T>(Func<LeaveTypeService, Task<T>> action) =>
        RunAsync((context, access) => action(new LeaveTypeService(context, access, TimeProvider.System)));

    private Task<T> BlockerAsync<T>(Func<BlockerTypeService, Task<T>> action) =>
        RunAsync((context, access) => action(new BlockerTypeService(context, access)));
}
