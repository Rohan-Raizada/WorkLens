using Microsoft.EntityFrameworkCore;
using WorkLens.Application.BlockerTypes;
using WorkLens.Domain.Entities;
using WorkLens.Infrastructure.Employees;
using WorkLens.Infrastructure.Persistence;
using WorkLens.Shared;

namespace WorkLens.Infrastructure.BlockerTypes;

/// <summary>Reads, changes and orders blocker types.</summary>
public sealed class BlockerTypeService(WorkLensDbContext dbContext, AccountAccess access) : IBlockerTypeService
{
    public async Task<IReadOnlyList<BlockerTypeSummary>> ListAsync(CancellationToken cancellationToken = default)
    {
        var types = await dbContext.BlockerTypes.AsNoTracking()
            .OrderBy(type => type.SortOrder)
            .ToListAsync(cancellationToken);
        return [.. types.Select(ToSummary)];
    }

    public async Task<BlockerTypeSummary> CreateAsync(
        BlockerTypeInput input,
        CancellationToken cancellationToken = default)
    {
        var valid = BlockerTypeRules.Validate(input);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        await EnsureFreeAsync(valid, ownId: null, cancellationToken);
        var last = await dbContext.BlockerTypes.MaxAsync(type => (int?)type.SortOrder, cancellationToken) ?? 0;
        var type = new BlockerType { Code = valid.Code!, Name = valid.Name!, SortOrder = last + 1 };
        dbContext.BlockerTypes.Add(type);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(type);
    }

    public async Task<BlockerTypeSummary> UpdateAsync(
        Guid typeId,
        string version,
        BlockerTypeInput input,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var type = await LoadForChangeAsync(typeId, version, cancellationToken);
        var valid = BlockerTypeRules.Validate(input with { Code = type.Code });
        await EnsureFreeAsync(valid, typeId, cancellationToken);
        type.Name = valid.Name!;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(type);
    }

    public async Task<BlockerTypeSummary> SetActiveAsync(
        Guid typeId,
        string version,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var type = await LoadForChangeAsync(typeId, version, cancellationToken);
        type.IsActive = isActive;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ToSummary(type);
    }

    public async Task<IReadOnlyList<BlockerTypeSummary>> ReorderAsync(
        IReadOnlyList<Guid> orderedIds,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        await access.LockWritesAsync(cancellationToken);
        var types = await dbContext.BlockerTypes.ToListAsync(cancellationToken);
        var isSameSet = orderedIds.Count == types.Count
            && orderedIds.ToHashSet().SetEquals(types.Select(type => type.Id));
        if (!isSameSet)
        {
            throw new DomainException(ErrorCodes.ReorderSetMismatch);
        }

        foreach (var type in types)
        {
            type.SortOrder = orderedIds.ToList().IndexOf(type.Id) + 1;
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return [.. types.OrderBy(type => type.SortOrder).Select(ToSummary)];
    }

    private static BlockerTypeSummary ToSummary(BlockerType type) =>
        new(type.Id, type.Code, type.Name, type.IsActive, Convert.ToBase64String(type.RowVersion));

    private async Task EnsureFreeAsync(BlockerTypeInput valid, Guid? ownId, CancellationToken cancellationToken)
    {
        var isTaken = await dbContext.BlockerTypes.AnyAsync(
            entry => (entry.Code == valid.Code || entry.Name == valid.Name) && entry.Id != ownId, cancellationToken);
        if (isTaken)
        {
            throw new DomainException(ErrorCodes.BlockerTypeCodeExists);
        }
    }

    private async Task<BlockerType> LoadForChangeAsync(
        Guid typeId,
        string version,
        CancellationToken cancellationToken)
    {
        await access.LockWritesAsync(cancellationToken);
        var type = await dbContext.BlockerTypes
            .SingleOrDefaultAsync(entry => entry.Id == typeId, cancellationToken)
            ?? throw new DomainException(ErrorCodes.ResourceNotFound);
        var current = Convert.ToBase64String(type.RowVersion);
        return string.Equals(current, version, StringComparison.Ordinal)
            ? type
            : throw DomainException.ConcurrencyConflict(current);
    }
}
