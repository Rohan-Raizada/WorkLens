namespace WorkLens.Application.Teams;

/// <summary>An active employee who can lead or join a team.</summary>
public sealed record TeamCandidate(Guid Id, string DisplayName, Guid? TeamId, string? TeamName);
