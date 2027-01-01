using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Calendar;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Calendar;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class HolidayServiceTests(TestDatabase database) : IAsyncLifetime
{
    private static readonly int Year = DateTime.UtcNow.Year + 1;

    private Guid _officeId;

    public async Task InitializeAsync()
    {
        // Inactive, so that accounts made by other tests still need no office.
        var office = new Office { Code = "HOL", Name = "Holiday office", TimeZoneId = "Asia/Kolkata", IsActive = false };
        await RunAsync(async (context, _) =>
        {
            await context.Holidays.IgnoreQueryFilters().ExecuteDeleteAsync();
            await context.Offices.IgnoreQueryFilters().Where(entry => entry.Code == "HOL").ExecuteDeleteAsync();
            context.Offices.Add(office);
            return await context.SaveChangesAsync();
        });
        _officeId = office.Id;
    }

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>A holiday needs an active office.</summary>
    [Fact]
    public async Task Create_ForAnInactiveOffice_IsRefused()
    {
        var failure = await Should.ThrowAsync<DomainException>(() => CreateAsync(Christmas()));

        failure.ErrorCode.ShouldBe(ErrorCodes.OfficeInactive);
    }

    /// <summary>LVE-S02: one office cannot have two holidays on a date.</summary>
    [Fact]
    [Trait("Scenario", "LVE-S02")]
    public async Task Create_GivenATakenDate_IsRefused()
    {
        await ActivateAsync();
        await CreateAsync(Christmas());

        var failure = await Should.ThrowAsync<DomainException>(() => CreateAsync(Christmas()));

        failure.ErrorCode.ShouldBe(ErrorCodes.HolidayDuplicateDate);
        await DeactivateAsync();
    }

    /// <summary>LVE-S11: saving over somebody else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "LVE-S11")]
    public async Task Update_GivenStaleVersion_IsRefused()
    {
        await ActivateAsync();
        var holiday = await CreateAsync(Christmas());
        await HolidaysAsync(service => service.UpdateAsync(holiday.Id, holiday.Version, Christmas() with { Name = "Noel" }));

        var failure = await Should.ThrowAsync<DomainException>(
            () => HolidaysAsync(service => service.UpdateAsync(holiday.Id, holiday.Version, Christmas())));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
        await DeactivateAsync();
    }

    /// <summary>Copying a year skips dates the target year already has.</summary>
    [Fact]
    public async Task Copy_SkipsDatesAlreadyThere()
    {
        await ActivateAsync();
        await CreateAsync(Christmas());
        await CreateAsync(Christmas() with { Date = new DateOnly(Year, 1, 26), Name = "Republic Day" });
        await CreateAsync(Christmas() with { Year = Year + 1, Date = new DateOnly(Year + 1, 12, 25) });

        var result = await HolidaysAsync(service => service.CopyAsync(new HolidayCopy(_officeId, Year, Year + 1)));

        (result.Created, result.Skipped).ShouldBe((1, 1));
        await DeactivateAsync();
    }

    private HolidayInput Christmas() => new(_officeId, Year, new DateOnly(Year, 12, 25), "Christmas", "Public");

    private Task<int> ActivateAsync() => SetActiveAsync(true);

    private Task<int> DeactivateAsync() => SetActiveAsync(false);

    private Task<int> SetActiveAsync(bool isActive) => RunAsync((context, _) => context.Offices
        .Where(office => office.Id == _officeId)
        .ExecuteUpdateAsync(change => change.SetProperty(office => office.IsActive, isActive)));

    private async Task<T> RunAsync<T>(Func<WorkLensDbContext, AccountAccess, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var permissions = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        return await action(context, new AccountAccess(context, permissions, TimeProvider.System));
    }

    private Task<T> HolidaysAsync<T>(Func<HolidayService, Task<T>> action) =>
        RunAsync((context, access) => action(new HolidayService(context, access, TimeProvider.System)));

    private Task<HolidaySummary> CreateAsync(HolidayInput input) =>
        HolidaysAsync(service => service.CreateAsync(input));
}
