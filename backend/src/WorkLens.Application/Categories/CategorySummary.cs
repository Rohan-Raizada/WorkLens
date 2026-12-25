namespace WorkLens.Application.Categories;

/// <summary>One category with the version needed to change it.</summary>
public sealed record CategorySummary
{
    public required Guid Id { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    public required int SortOrder { get; init; }

    public required bool IsActive { get; init; }

    public required string Version { get; init; }
}
