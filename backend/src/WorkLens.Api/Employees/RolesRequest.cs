namespace WorkLens.Api.Employees;

public sealed record RolesRequest(IReadOnlyList<Guid>? RoleIds);
