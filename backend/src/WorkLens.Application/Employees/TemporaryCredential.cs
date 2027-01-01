namespace WorkLens.Application.Employees;

/// <summary>Shown once after creating an account or resetting its password; never stored in plain text.</summary>
public sealed record TemporaryCredential(Guid Id, string EmployeeCode, string Email, string TemporaryPassword);
