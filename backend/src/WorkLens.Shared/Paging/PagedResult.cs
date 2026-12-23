namespace WorkLens.Shared.Paging;

/// <summary>Standard paged response envelope returned by every offset-paged list endpoint.</summary>
public sealed class PagedResult<TItem>
{
    public required IReadOnlyList<TItem> Items { get; init; }

    public required int Page { get; init; }

    public required int PageSize { get; init; }

    public int? TotalCount { get; init; }

    public int? TotalPages => TotalCount.HasValue && PageSize > 0
        ? (int)Math.Ceiling((double)TotalCount.Value / PageSize)
        : null;

    public bool HasPreviousPage => Page > PagingLimits.DefaultPageNumber;

    public bool HasNextPage => TotalPages.HasValue && Page < TotalPages.Value;
}
