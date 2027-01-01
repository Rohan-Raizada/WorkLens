namespace WorkLens.Application.Teams;

/// <summary>Teams and their members (EMP-05).</summary>
public interface ITeamService
{
    Task<IReadOnlyList<TeamSummary>> ListAsync(bool includeInactive, CancellationToken cancellationToken = default);

    Task<TeamSummary> GetAsync(Guid teamId, CancellationToken cancellationToken = default);

    Task<TeamSummary> CreateAsync(TeamInput input, CancellationToken cancellationToken = default);

    Task<TeamSummary> UpdateAsync(
        Guid teamId,
        string version,
        TeamInput input,
        CancellationToken cancellationToken = default);
}
