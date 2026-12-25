using WorkLens.Shared.Paging;

namespace WorkLens.Application.Projects;

/// <summary>Filters and page of the project list.</summary>
public sealed record ProjectListQuery(
    string? Q = null,
    int Page = PagingLimits.DefaultPageNumber,
    int PageSize = PagingLimits.DefaultPageSize,
    bool ShowArchived = false);
