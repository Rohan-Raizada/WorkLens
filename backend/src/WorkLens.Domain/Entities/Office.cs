using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>An organization office with its own IANA time zone and working calendar (created in CFG-04, never seeded).</summary>
public sealed class Office : AuditableEntityBase
{
    public required string Code { get; set; }

    public required string Name { get; set; }

    public required string TimeZoneId { get; set; }

    public bool IsActive { get; set; } = true;
}
