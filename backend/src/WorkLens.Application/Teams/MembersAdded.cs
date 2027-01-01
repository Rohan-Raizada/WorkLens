namespace WorkLens.Application.Teams;

public sealed record MembersAdded(IReadOnlyList<Guid> Added, IReadOnlyList<Guid> Skipped);
