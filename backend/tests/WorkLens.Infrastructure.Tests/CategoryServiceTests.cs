using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using WorkLens.Application.Categories;
using WorkLens.Infrastructure.Authentication;
using WorkLens.Infrastructure.Categories;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Tests;

[Collection(SharedDatabaseGroup.Name)]
[Trait("Category", "Integration")]
public class CategoryServiceTests(TestDatabase database) : IAsyncLifetime
{
    public Task InitializeAsync() =>
        RunAsync((_, context) => context.WorkCategories.ExecuteDeleteAsync());

    public Task DisposeAsync() => Task.CompletedTask;

    /// <summary>CFG-S01: a new category is listed as active.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S01")]
    public async Task Create_ListsAnActiveCategory()
    {
        await CreateAsync("CODE_REVIEW", "Code review");

        var listed = (await ListAsync()).ShouldHaveSingleItem();

        listed.Code.ShouldBe("CODE_REVIEW");
        listed.IsActive.ShouldBeTrue();
    }

    /// <summary>CFG-S03: neither the code nor the name can be used twice.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S03")]
    public async Task Create_GivenATakenCodeOrName_IsRefused()
    {
        await CreateAsync("DEVELOPMENT", "Development");

        var code = await Should.ThrowAsync<DomainException>(() => CreateAsync("DEVELOPMENT", "Other"));
        var name = await Should.ThrowAsync<DomainException>(() => CreateAsync("OTHER", "DEVELOPMENT"));

        code.ErrorCode.ShouldBe(ErrorCodes.CategoryCodeExists);
        name.ErrorCode.ShouldBe(ErrorCodes.CategoryNameExists);
    }

    /// <summary>CFG-S04: an inactive category still owns its code.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S04")]
    public async Task Create_GivenTheCodeOfAnInactiveCategory_IsRefused()
    {
        var first = await CreateAsync("RESEARCH", "Research");
        await CreateAsync("TESTING", "Testing");
        await SetActiveAsync(first, isActive: false);

        var failure = await Should.ThrowAsync<DomainException>(() => CreateAsync("RESEARCH", "Research again"));

        failure.ErrorCode.ShouldBe(ErrorCodes.CategoryCodeExists);
    }

    /// <summary>CFG-S07: the only active category stays active.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S07")]
    public async Task Deactivate_TheOnlyActiveCategory_IsRefused()
    {
        var only = await CreateAsync("ONLY", "Only one");

        var failure = await Should.ThrowAsync<DomainException>(() => SetActiveAsync(only, isActive: false));

        failure.ErrorCode.ShouldBe(ErrorCodes.LastActiveCategory);
    }

    /// <summary>CFG-S10: saving over somebody else's change is refused.</summary>
    [Fact]
    [Trait("Scenario", "CFG-S10")]
    public async Task Update_GivenStaleVersion_IsRefused()
    {
        var category = await CreateAsync("DOCS", "Documentation");
        await UpdateAsync(category, "Writing");

        var failure = await Should.ThrowAsync<DomainException>(() => UpdateAsync(category, "Docs"));

        failure.ErrorCode.ShouldBe(ErrorCodes.ConcurrencyConflict);
    }

    private async Task<T> RunAsync<T>(Func<CategoryService, WorkLensDbContext, Task<T>> action)
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<WorkLensDbContext>();
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var lookup = new PermissionLookup(context, cache, Options.Create(new AuthOptions()));
        var access = new AccountAccess(context, lookup, TimeProvider.System);
        return await action(new CategoryService(context, access), context);
    }

    private Task<CategorySummary> CreateAsync(string code, string name) =>
        RunAsync((service, _) => service.CreateAsync(new(code, name, null, 0)));

    private Task<IReadOnlyList<CategorySummary>> ListAsync() => RunAsync((service, _) => service.ListAsync());

    private Task<CategorySummary> UpdateAsync(CategorySummary category, string name) =>
        RunAsync((service, _) => service.UpdateAsync(
            category.Id, category.Version, new(category.Code, name, null, 0)));

    private Task<CategorySummary> SetActiveAsync(CategorySummary category, bool isActive) =>
        RunAsync((service, _) => service.SetActiveAsync(category.Id, category.Version, isActive));
}
