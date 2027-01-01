using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>A kind of company activity and how its time counts (CFG-02). Deactivated, never deleted.</summary>
public sealed class ActivityType : AuditableEntityBase
{
    public required string Code { get; init; }

    public required string Name { get; set; }

    public required ReportingBucket Bucket { get; set; }

    public Guid? DefaultWorkCategoryId { get; set; }

    public bool CountsAsWork { get; set; } = true;

    public bool Mandatory { get; set; }

    public bool NonBillable { get; set; } = true;

    public int? DefaultDurationMinutes { get; set; }

    public bool IsActive { get; set; } = true;
}
