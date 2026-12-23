namespace WorkLens.Shared.Paging;

/// <summary>Pagination and sorting inputs supplied by a list endpoint caller.</summary>
public sealed record PageRequest
{
    public int Page { get; init; } = PagingLimits.DefaultPageNumber;

    public int PageSize { get; init; } = PagingLimits.DefaultPageSize;

    public string? Sort { get; init; }

    public bool IncludeTotal { get; init; } = true;

    public Result<PageRequest> Validate()
    {
        if (Page < PagingLimits.DefaultPageNumber)
        {
            return Result.Failure<PageRequest>(
                new Error(ErrorCodes.ValidationFailed, ErrorCatalog.Resolve(ErrorCodes.ValidationFailed).MessageKey));
        }

        if (PageSize < 1)
        {
            return Result.Failure<PageRequest>(
                new Error(ErrorCodes.ValidationFailed, ErrorCatalog.Resolve(ErrorCodes.ValidationFailed).MessageKey));
        }

        if (PageSize > PagingLimits.MaxPageSize)
        {
            return Result.Failure<PageRequest>(
                new Error(ErrorCodes.PageSizeTooLarge, ErrorCatalog.Resolve(ErrorCodes.PageSizeTooLarge).MessageKey));
        }

        return Result.Success(this);
    }
}
