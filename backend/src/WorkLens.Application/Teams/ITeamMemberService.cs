namespace WorkLens.Application.Teams;

/// <summary>Who belongs to a team (EMP-05 rules 3 to 5).</summary>
public interface ITeamMemberService
{
    Task<IReadOnlyList<TeamMember>> ListAsync(Guid teamId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TeamCandidate>> CandidatesAsync(CancellationToken cancellationToken = default);

    Task<MembersAdded> AddAsync(Guid teamId, MembersInput input, CancellationToken cancellationToken = default);

    /// <summary>Returns true when the removed member was the lead.</summary>
    Task<bool> RemoveAsync(Guid teamId, Guid employeeId, CancellationToken cancellationToken = default);
}
