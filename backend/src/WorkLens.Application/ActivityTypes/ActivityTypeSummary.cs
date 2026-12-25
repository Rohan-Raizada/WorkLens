namespace WorkLens.Application.ActivityTypes;

/// <summary>One activity type with the version needed to change it.</summary>
public sealed record ActivityTypeSummary
{
    public required Guid Id { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }

    public required string Bucket { get; init; }

    public Guid? DefaultWorkCategoryId { get; init; }

    public required bool CountsAsWork { get; init; }

    public required bool Mandatory { get; init; }

    public required bool NonBillable { get; init; }

    public int? DefaultDurationMinutes { get; init; }

    public required bool IsActive { get; init; }

    public required string Version { get; init; }
}
