using Microsoft.EntityFrameworkCore;
using WorkLens.Application.Categories;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.Categories;

/// <summary>Reads and changes categories, one write at a time inside a transaction.</summary>
public sealed class CategoryService(WorkLensDbContext dbContext, AccountAccess access) : ICategoryService
{
    public async Task<IReadOnlyList<CategorySummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        var categories = await dbContext.WorkCategories.AsNoTracking()
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Name)
            .ToListAsync(cancellationToken);
        return [.. categories.Select(ToSummary)];
    }

    public async Task<CategorySummary> CreateAsync(
        CategoryInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = CategoryRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        if (await dbContext.WorkCategories.AnyAsync(entry => entry.Code == valid.Code, cancellationToken))
        {
            throw new DomainException(ErrorCodes.CategoryCodeExists);
        }

        await EnsureNameFreeAsync(valid.Name!, ownId: null, cancellationToken);
        var category = new WorkCategory
        {
            Code = valid.Code!,
            Name = valid.Name!,
            Description = valid.Description,
            SortOrder = valid.SortOrder,
        };
        dbContext.WorkCategories.Add(category);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(category);
    }

    public async Task<CategorySummary> UpdateAsync(
        Guid categoryId,
        string version,
        CategoryInput input,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var category = await LoadForChangeAsync(categoryId, version, cancellationToken);
        // The code never changes, whatever was sent.
        var valid = CategoryRules.Validate(input with { Code = category.Code });
        await EnsureNameFreeAsync(valid.Name!, categoryId, cancellationToken);
        category.Name = valid.Name!;
        category.Description = valid.Description;
        category.SortOrder = valid.SortOrder;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(category);
    }

    public async Task<CategorySummary> SetActiveAsync(
        Guid categoryId,
        string version,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var category = await LoadForChangeAsync(categoryId, version, cancellationToken);
        var hasAnother = await dbContext.WorkCategories.AnyAsync(
            entry => entry.IsActive && entry.Id != categoryId, cancellationToken);
        if (!isActive && !hasAnother)
        {
            throw new DomainException(ErrorCodes.LastActiveCategory);
        }

        category.IsActive = isActive;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(category);
    }

    private static CategorySummary ToSummary(WorkCategory category) => new()
    {
        Id = category.Id,
        Code = category.Code,
        Name = category.Name,
        Description = category.Description,
        SortOrder = category.SortOrder,
        IsActive = category.IsActive,
        Version = Convert.ToBase64String(category.RowVersion),
    };

    private async Task EnsureNameFreeAsync(string name, Guid? ownId, CancellationToken cancellationToken)
    {
        var isTaken = await dbContext.WorkCategories.AnyAsync(
            entry => entry.Name == name && entry.Id != ownId, cancellationToken);
        if (isTaken)
        {
            throw new DomainException(ErrorCodes.CategoryNameExists);
        }
    }

    private async Task<WorkCategory> LoadForChangeAsync(
        Guid categoryId,
        string version,
        CancellationToken cancellationToken)
    {
        await access.LockWritesAsync(cancellationToken);
        var category = await dbContext.WorkCategories
            .SingleOrDefaultAsync(entry => entry.Id == categoryId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        var current = Convert.ToBase64String(category.RowVersion);
        return string.Equals(current, version, StringComparison.Ordinal)
            ? category
            : throw DomainException.ConcurrencyConflict(current);
    }
}
