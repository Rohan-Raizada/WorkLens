namespace WorkLens.Application.Employees;

/// <summary>The details an administrator may edit (EMP-03 rule 1).</summary>
public sealed record EmployeeChanges(string? DisplayName, string? Email, DateOnly? JoiningDate, Guid? OfficeId = null);
