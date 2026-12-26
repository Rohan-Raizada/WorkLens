namespace WorkLens.Application.Teams;

public sealed record MembersAdded(
    IReadOnlyList<Guid> Added,
    IReadOnlyList<MovedMember> Moved,
    IReadOnlyList<Guid> Skipped);
