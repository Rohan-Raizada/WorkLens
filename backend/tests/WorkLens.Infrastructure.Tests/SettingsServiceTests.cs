using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Settings;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Infrastructure.Settings;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class SettingsServiceTests(TestDatabase database) : IAsyncLifetime
{
    public Task InitializeAsync() => ClearAsync();

    // Other tests rely on the default password rules.
    public Task DisposeAsync() => ClearAsync();

    /// <summary>CFG-S44: a saved value is what the next read returns.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S44")]
    public async Task Save_IsSeenByTheNextRead()
    {
        await SaveAsync(new SettingChange(SettingKeys.EditWindowDays, "3", string.Empty));

        var values = await RunAsync((service, _) => service.ValuesAsync());

        values[SettingKeys.EditWindowDays].ShouldBe("3");
        values[SettingKeys.DailyHourLimit].ShouldBe("24");
    }

    /// <summary>CFG-S35: one bad value stops the whole batch.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S35")]
    public async Task Save_GivenOneInvalidValue_SavesNothing()
    {
        await Should.ThrowAsync<DomainException>(() => SaveAsync(
            new SettingChange(SettingKeys.EditWindowDays, "3", string.Empty),
            new SettingChange(SettingKeys.EscalationDays, "99", string.Empty)));

        var values = await RunAsync((service, _) => service.ValuesAsync());

        values[SettingKeys.EditWindowDays].ShouldBe("7");
    }

    /// <summary>CFG-S42: saving over somebody else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S42")]
    public async Task Save_GivenAStaleVersion_IsRefused()
    {
        await SaveAsync(new SettingChange(SettingKeys.EditWindowDays, "3", string.Empty));

        var failure = await Should.ThrowAsync<DomainException>(
            () => SaveAsync(new SettingChange(SettingKeys.EditWindowDays, "5", string.Empty)));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    private Task<int> ClearAsync() => RunAsync((_, context) => context.SystemSettings.ExecuteDeleteAsync());

    private async Task<T> RunAsync<T>(Func<SettingsService, WorkLensDbContext, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        var access = new AccountAccess(context, lookup, TimeProvider.System);
        return await action(new SettingsService(context, access), context);
    }

    private Task<IReadOnlyList<SettingItem>> SaveAsync(params SettingChange[] changes) =>
        RunAsync((service, _) => service.SaveAsync(changes));
}
