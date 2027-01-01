namespace WorkLens.Application.BlockerTypes;

/// <summary>Blocker types (CFG-06).</summary>
public interface IBlockerTypeService
{
    Task<IReadOnlyList<BlockerTypeSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<BlockerTypeSummary> CreateAsync(BlockerTypeInput input, CancellationToken cancellationToken = default);

    Task<BlockerTypeSummary> UpdateAsync(
        Guid typeId,
        string version,
        BlockerTypeInput input,
        CancellationToken cancellationToken = default);

    Task<BlockerTypeSummary> SetActiveAsync(
        Guid typeId,
        string version,
        bool isActive,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BlockerTypeSummary>> ReorderAsync(
        IReadOnlyList<Guid> orderedIds,
        CancellationToken cancellationToken = default);
}
