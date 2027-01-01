namespace WorkLens.Application.Teams;

/// <summary>Somebody who can be put in a team; <paramref name="CanLead"/> marks leads and above.</summary>
public sealed record TeamCandidate(Guid Id, string DisplayName, IReadOnlyList<Guid> TeamIds, bool CanLead);
