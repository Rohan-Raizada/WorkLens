namespace WorkLens.Application.LeaveTypes;

/// <summary>Leave types (CFG-05).</summary>
public interface ILeaveTypeService
{
    Task<IReadOnlyList<LeaveTypeSummary>> ListAsync(CancellationToken cancellationToken = default);

    Task<LeaveTypeSummary> CreateAsync(LeaveTypeInput input, CancellationToken cancellationToken = default);

    Task<LeaveTypeSummary> UpdateAsync(
        Guid typeId,
        string version,
        LeaveTypeInput input,
        CancellationToken cancellationToken = default);

    Task<LeaveTypeSummary> SetActiveAsync(
        Guid typeId,
        string version,
        bool isActive,
        CancellationToken cancellationToken = default);
}
