namespace WorkLens.Application.Offices;

/// <summary>One office with its head count and the version needed to change it.</summary>
public sealed record OfficeSummary
{
    public required Guid Id { get; init; }

    public required string Code { get; init; }

    public required string Name { get; init; }

    public required string TimeZoneId { get; init; }

    public required bool IsActive { get; init; }

    public required int StaffCount { get; init; }

    public required string Version { get; init; }
}
