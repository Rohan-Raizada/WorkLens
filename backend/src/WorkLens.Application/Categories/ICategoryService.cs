namespace WorkLens.Application.Categories;

/// <summary>The list of work categories (CFG-01).</summary>
public interface ICategoryService
{
    Task<IReadOnlyList<CategorySummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<CategorySummary> CreateAsync(CategoryInput input, CancellationToken cancellationToken = default);

    Task<CategorySummary> UpdateAsync(
        Guid categoryId,
        string version,
        CategoryInput input,
        CancellationToken cancellationToken = default);

    Task<CategorySummary> SetActiveAsync(
        Guid categoryId,
        string version,
        bool isActive,
        CancellationToken cancellationToken = default);
}
