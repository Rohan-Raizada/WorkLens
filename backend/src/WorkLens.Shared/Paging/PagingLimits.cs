namespace WorkLens.Shared.Paging;

/// <summary>Shared pagination limits used across all list endpoints so requests stay bounded.</summary>
public static class PagingLimits
{
    public const int DefaultPageNumber = 1;
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;
    public const int MaxInListSize = 100;
}
