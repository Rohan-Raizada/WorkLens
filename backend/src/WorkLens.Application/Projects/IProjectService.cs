using WorkLens.Shared.Paging;

namespace WorkLens.Application.Projects;

/// <summary>Projects the caller may see and change (PRJ-01, PRJ-02).</summary>
public interface IProjectService
{
    Task<PagedResult<ProjectSummary>> ListAsync(
        Guid callerId,
        ProjectListQuery query,
        CancellationToken cancellationToken = default);

    Task<ProjectDetail> GetAsync(Guid callerId, Guid projectId, CancellationToken cancellationToken = default);

    Task<ProjectDetail> CreateAsync(
        Guid callerId,
        ProjectInput input,
        CancellationToken cancellationToken = default);

    Task<ProjectDetail> UpdateAsync(
        Guid callerId,
        Guid projectId,
        string version,
        ProjectInput input,
        CancellationToken cancellationToken = default);
}
