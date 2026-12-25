namespace WorkLens.Application.ActivityTypes;

/// <summary>The list of company activity types (CFG-02).</summary>
public interface IActivityTypeService
{
    Task<IReadOnlyList<ActivityTypeSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<ActivityTypeSummary> CreateAsync(ActivityTypeInput input, CancellationToken cancellationToken = default);

    Task<ActivityTypeSummary> UpdateAsync(
        Guid typeId,
        string version,
        ActivityTypeInput input,
        CancellationToken cancellationToken = default);

    Task<ActivityTypeSummary> SetActiveAsync(
        Guid typeId,
        string version,
        bool isActive,
        CancellationToken cancellationToken = default);
}
