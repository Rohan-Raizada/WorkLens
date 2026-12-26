namespace WorkLens.Application.Employees;

/// <summary>What an administrator sends to create an account (EMP-02).</summary>
public sealed record NewEmployeeInput(
    string? FirstName,
    string? LastName,
    string? Email,
    DateOnly? JoiningDate,
    IReadOnlyList<Guid>? RoleIds,
    Guid? OfficeId = null,
    Guid? TeamId = null);
