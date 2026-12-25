namespace WorkLens.Api.Projects;

public sealed record ProjectMembersInput(IReadOnlyList<Guid>? EmployeeIds);
