namespace WorkLens.Application.Projects;

/// <summary>Who works on a project and who leads it (PRJ-03).</summary>
public interface IProjectMemberService
{
    Task<IReadOnlyList<ProjectMemberSummary>> ListAsync(
        Guid callerId,
        Guid projectId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PersonOption>> PeopleAsync(CancellationToken cancellationToken = default);

    Task AddAsync(
        Guid callerId,
        Guid projectId,
        IReadOnlyList<Guid> employeeIds,
        CancellationToken cancellationToken = default);

    Task RemoveAsync(
        Guid callerId,
        Guid projectId,
        Guid employeeId,
        CancellationToken cancellationToken = default);

    Task TransferAsync(
        Guid callerId,
        Guid projectId,
        Guid ownerId,
        CancellationToken cancellationToken = default);
}
