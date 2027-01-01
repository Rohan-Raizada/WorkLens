namespace WorkLens.Domain.Common;

/// <summary>Base class for mutable, auditable, soft-deletable domain entities.</summary>
public abstract class AuditableEntityBase : EntityBase, IAuditableEntity, ISoftDeletable
{
    public DateTime CreatedUtc { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public DateTime UpdatedUtc { get; set; }

    public Guid? UpdatedByUserId { get; set; }

    public byte[] RowVersion { get; set; } = [];

    public bool IsDeleted { get; private set; }

    public DateTime? DeletedUtc { get; private set; }

    public Guid? DeletedByUserId { get; private set; }

    public void MarkDeleted(Guid? deletedByUserId, DateTime deletedUtc)
    {
        if (IsDeleted)
        {
            return;
        }

        IsDeleted = true;
        DeletedByUserId = deletedByUserId;
        DeletedUtc = deletedUtc;
    }
}
