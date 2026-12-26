#pragma warning disable MA0048
namespace WorkLens.Application.Work;

public sealed record CorrectionInput(string? Reason, string? Changes);

public sealed record CorrectionView(Guid Id, string EmployeeName, DateOnly WeekStart, string Reason, string Changes, string Status, string? Comment);

/// <summary>Asking for an approved week to be reopened (TMS-04).</summary>
public interface ICorrectionService
{
    Task<IReadOnlyList<CorrectionView>> ListAsync(Guid callerId, bool team, CancellationToken cancellationToken = default);
    Task RequestAsync(Guid callerId, Guid timesheetId, CorrectionInput input, CancellationToken cancellationToken = default);
    Task DecideAsync(Guid callerId, Guid correctionId, DecisionInput input, CancellationToken cancellationToken = default);
}
