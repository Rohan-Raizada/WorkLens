namespace WorkLens.Domain.Common;

/// <summary>Tracks creation/update timestamps, actors, and optimistic concurrency row version.</summary>
public interface IAuditableEntity
{
    DateTime CreatedUtc { get; set; }

    Guid? CreatedByUserId { get; set; }

    DateTime UpdatedUtc { get; set; }

    Guid? UpdatedByUserId { get; set; }

    byte[] RowVersion { get; set; }
}
