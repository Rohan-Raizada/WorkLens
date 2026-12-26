using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>A non-working date of one office (LVE-01).</summary>
public sealed class Holiday : AuditableEntityBase
{
    public required Guid OfficeId { get; init; }

    public required DateOnly Date { get; set; }

    public required string Name { get; set; }

    public required HolidayKind Kind { get; set; }
}
