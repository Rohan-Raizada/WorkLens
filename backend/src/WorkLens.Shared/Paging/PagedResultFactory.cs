namespace WorkLens.Shared.Paging;

/// <summary>Creates <see cref="PagedResult{TItem}"/> pages from in-memory collections with bounds validation.</summary>
public static class PagedResultFactory
{
    public static Result<PagedResult<TItem>> CreateFromAllItems<TItem>(
        IReadOnlyList<TItem> allItems,
        PageRequest pageRequest)
    {
        var validation = pageRequest.Validate();
        if (validation.IsFailure)
        {
            return Result.Failure<PagedResult<TItem>>(validation.Error);
        }

        var skipCount = (long)(pageRequest.Page - 1) * pageRequest.PageSize;
        IReadOnlyList<TItem> pageItems = skipCount >= allItems.Count
            ? []
            : [.. allItems.Skip((int)skipCount).Take(pageRequest.PageSize)];

        var result = new PagedResult<TItem>
        {
            Items = pageItems,
            Page = pageRequest.Page,
            PageSize = pageRequest.PageSize,
            TotalCount = pageRequest.IncludeTotal ? allItems.Count : null,
        };

        return Result.Success(result);
    }
}
