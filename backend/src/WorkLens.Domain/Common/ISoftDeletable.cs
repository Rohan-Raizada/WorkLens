namespace WorkLens.Domain.Common;

/// <summary>Marks entities that are softly deleted rather than physically removed from SQL tables.</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; }

    DateTime? DeletedUtc { get; }

    Guid? DeletedByUserId { get; }

    void MarkDeleted(Guid? deletedByUserId, DateTime deletedUtc);
}
