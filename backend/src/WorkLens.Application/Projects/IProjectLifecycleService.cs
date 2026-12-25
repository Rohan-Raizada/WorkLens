namespace WorkLens.Application.Projects;

/// <summary>Moves a project through its lifecycle (PRJ-04).</summary>
public interface IProjectLifecycleService
{
    Task ChangeAsync(
        Guid callerId,
        Guid projectId,
        string version,
        ProjectStatusChange change,
        CancellationToken cancellationToken = default);

    Task UnarchiveAsync(
        Guid callerId,
        Guid projectId,
        string version,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProjectHistoryEntry>> HistoryAsync(
        Guid callerId,
        Guid projectId,
        CancellationToken cancellationToken = default);
}
