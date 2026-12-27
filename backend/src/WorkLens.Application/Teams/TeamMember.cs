namespace WorkLens.Application.Teams;

public sealed record TeamMember(Guid Id, string EmployeeCode, string DisplayName, string Email, DateOnly JoiningDate, string Role);
