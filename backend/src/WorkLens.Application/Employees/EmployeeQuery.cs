namespace WorkLens.Application.Employees;

/// <summary>What to look for in the directory. A missing status means active accounts only.</summary>
public sealed record EmployeeQuery(string? Search = null, Guid? TeamId = null, Guid? RoleId = null, string? Status = null);
