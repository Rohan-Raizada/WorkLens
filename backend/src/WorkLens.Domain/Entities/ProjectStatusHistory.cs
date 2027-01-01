using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>One status change of a project.</summary>
public sealed class ProjectStatusHistory : AuditableEntityBase
{
    public required Guid ProjectId { get; init; }

    public required ProjectStatus FromStatus { get; init; }

    public required ProjectStatus ToStatus { get; init; }

    public required Guid ChangedById { get; init; }

    public required DateTime ChangedUtc { get; init; }

    public string? Reason { get; init; }
}
