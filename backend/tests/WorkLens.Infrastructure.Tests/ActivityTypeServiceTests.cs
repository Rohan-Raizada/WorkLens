using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.ActivityTypes;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.ActivityTypes;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class ActivityTypeServiceTests(TestDatabase database) : IAsyncLifetime
{
    private static readonly ActivityTypeInput Hackathon =
        new("HACKATHON", "Hackathon", "CompanyActivity", null, true, false, true, 120);

    public Task InitializeAsync() =>
        RunAsync((_, context) => context.ActivityTypes.ExecuteDeleteAsync());

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>CFG-S19: a new type keeps its bucket and flags.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S19")]
    public async Task Create_KeepsBucketAndFlags()
    {
        await CreateAsync(Hackathon);

        var listed = (await RunAsync((service, _) => service.ListAsync())).ShouldHaveSingleItem();

        listed.Bucket.ShouldBe("CompanyActivity");
        (listed.CountsAsWork, listed.Mandatory, listed.NonBillable).ShouldBe((true, false, true));
        listed.IsActive.ShouldBeTrue();
    }

    /// <summary>CFG-S21: neither the code nor the name can be used twice.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S21")]
    public async Task Create_GivenATakenCodeOrName_IsRefused()
    {
        await CreateAsync(Hackathon);

        var code = await Should.ThrowAsync<DomainException>(
            () => CreateAsync(Hackathon with { Name = "Other" }));
        var name = await Should.ThrowAsync<DomainException>(
            () => CreateAsync(Hackathon with { Code = "OTHER", Name = "HACKATHON" }));

        code.ErrorCode.ShouldBe(ErrorCodes.ActivityTypeCodeExists);
        name.ErrorCode.ShouldBe(ErrorCodes.ActivityTypeNameExists);
    }

    /// <summary>CFG-S22: an inactive work category cannot be chosen as the default.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S22")]
    public async Task Create_GivenAnInactiveDefaultCategory_IsRefused()
    {
        var category = new WorkCategory { Code = "OLD_ONE", Name = "Retired category", IsActive = false };
        await RunAsync(async (_, context) =>
        {
            await context.WorkCategories.Where(entry => entry.Code == category.Code).ExecuteDeleteAsync();
            context.WorkCategories.Add(category);
            return await context.SaveChangesAsync();
        });

        var failure = await Should.ThrowAsync<DomainException>(
            () => CreateAsync(Hackathon with { DefaultWorkCategoryId = category.Id }));

        failure.ErrorCode.ShouldBe(ErrorCodes.CategoryInactive);
    }

    /// <summary>CFG-S29: saving over somebody else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S29")]
    public async Task Update_GivenStaleVersion_IsRefused()
    {
        var created = await CreateAsync(Hackathon);
        await UpdateAsync(created, Hackathon with { Name = "Hack week" });

        var failure = await Should.ThrowAsync<DomainException>(
            () => UpdateAsync(created, Hackathon with { Name = "Hack day" }));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    private async Task<T> RunAsync<T>(Func<ActivityTypeService, WorkLensDbContext, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        var access = new AccountAccess(context, lookup, TimeProvider.System);
        return await action(new ActivityTypeService(context, access), context);
    }

    private Task<ActivityTypeSummary> CreateAsync(ActivityTypeInput input) =>
        RunAsync((service, _) => service.CreateAsync(input));

    private Task<ActivityTypeSummary> UpdateAsync(ActivityTypeSummary type, ActivityTypeInput input) =>
        RunAsync((service, _) => service.UpdateAsync(type.Id, type.Version, input));
}
