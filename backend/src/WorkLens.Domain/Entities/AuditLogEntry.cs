using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>Immutable record written automatically for every entity insert, update, or soft delete (ADT-02).</summary>
public sealed class AuditLogEntry : EntityBase
{
    public required string EntityName { get; init; }

    public required string EntityId { get; init; }

    public required string Action { get; init; }

    public Guid? ActorUserId { get; init; }

    public string? CorrelationId { get; init; }

    public required DateTime OccurredUtc { get; init; }

    public string? OldValuesJson { get; init; }

    public string? NewValuesJson { get; init; }
}
