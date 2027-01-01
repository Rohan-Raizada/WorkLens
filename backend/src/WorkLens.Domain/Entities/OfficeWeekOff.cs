using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>One weekly off day of an office, part of the set that applies from a date (CFG-04).</summary>
public sealed class OfficeWeekOff : AuditableEntityBase
{
    public required Guid OfficeId { get; init; }

    public required DateOnly EffectiveFrom { get; init; }

    public required DayOfWeek Day { get; init; }

    /// <summary>Which occurrences in a month are off: bit 0 for the first up to bit 4 for the fifth.</summary>
    public required int Occurrences { get; init; }
}
