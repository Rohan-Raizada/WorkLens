using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>A project that people log work against (PRJ).</summary>
public sealed class Project : AuditableEntityBase
{
    public required string Code { get; init; }

    public required string Name { get; set; }

    public string? Description { get; set; }

    public required ProjectType Type { get; set; }

    public ProjectStatus Status { get; set; } = ProjectStatus.Planned;

    /// <summary>What unarchiving goes back to; set only while archived.</summary>
    public ProjectStatus? StatusBeforeArchive { get; set; }

    public required Guid OwnerId { get; set; }

    public required DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    public decimal? EstimatedHours { get; set; }
}
