namespace WorkLens.Application.Projects;

/// <summary>A project with what the caller may do with it.</summary>
public sealed record ProjectDetail
{
    public required Guid Id { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    public required string Type { get; init; }

    public required string Status { get; init; }

    public required Guid OwnerId { get; init; }

    public required string OwnerName { get; init; }

    public required DateOnly StartDate { get; init; }

    public DateOnly? EndDate { get; init; }

    public decimal? EstimatedHours { get; init; }

    public required bool CanEdit { get; init; }

    public required bool CanManageMembers { get; init; }

    public required IReadOnlyList<string> AllowedStatuses { get; init; }

    public required bool CanUnarchive { get; init; }

    public required string Version { get; init; }
}
