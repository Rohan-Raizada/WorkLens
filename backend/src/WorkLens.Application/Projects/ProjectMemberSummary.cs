namespace WorkLens.Application.Projects;

public sealed record ProjectMemberSummary(Guid EmployeeId, string Name, bool IsOwner, DateOnly JoinedOn, string Role);
