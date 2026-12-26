#pragma warning disable MA0048
namespace WorkLens.Application.Work;

public sealed record DueTask(Guid Id, string Key, string Title, string Status, DateOnly? DueDate, bool Overdue);

public sealed record TeamMemberDay(Guid EmployeeId, string Name, int LoggedMinutes, int ExpectedMinutes, int OpenTasks, int OpenBlockers, int MissingDays);

/// <summary>Developer view: own tasks and unlogged days. Manager view: one row per team member this week.</summary>
public sealed record DashboardDetails(IReadOnlyList<DueTask> Tasks, IReadOnlyList<DateOnly> MissingDays, IReadOnlyList<TeamMemberDay> Team);

public sealed record ProjectProgress(int Tasks, int Completed, int Blocked, decimal EstimateHours, decimal ActualHours, int PercentComplete);

public interface IInsightService
{
    Task<DashboardDetails> DashboardAsync(Guid callerId, CancellationToken cancellationToken = default);

    Task<ProjectProgress> ProjectAsync(Guid callerId, Guid projectId, CancellationToken cancellationToken = default);
}
