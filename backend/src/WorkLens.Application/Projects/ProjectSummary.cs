namespace WorkLens.Application.Projects;

/// <summary>One row of the project list.</summary>
public sealed record ProjectSummary
{
    public required Guid Id { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }

    public required string Type { get; init; }

    public required string Status { get; init; }

    public required string OwnerName { get; init; }

    public required int MemberCount { get; init; }

    public decimal? EstimatedHours { get; init; }
}
