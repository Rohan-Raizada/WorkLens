namespace WorkLens.Application.Teams;

public sealed record MembersInput(IReadOnlyList<Guid>? EmployeeIds);
