namespace WorkLens.Application.Employees;

public sealed record Profile(
    string EmployeeCode,
    string DisplayName,
    string? PreferredName,
    string Email,
    string? Phone,
    string? TeamName,
    string? ManagerName,
    string? OfficeName,
    IReadOnlyList<string> Roles,
    DateOnly JoiningDate,
    string Version);
