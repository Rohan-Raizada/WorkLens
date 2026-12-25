namespace WorkLens.Application.Employees;

/// <summary>Somebody who could be chosen as a manager.</summary>
public sealed record ManagerOption(Guid Id, string DisplayName, bool CanApproveLeave);
