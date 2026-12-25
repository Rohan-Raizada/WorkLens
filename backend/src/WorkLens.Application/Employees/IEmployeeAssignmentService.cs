namespace WorkLens.Application.Employees;

/// <summary>Roles and reporting line of an existing account (EMP-04).</summary>
public interface IEmployeeAssignmentService
{
    Task<IReadOnlyList<ManagerOption>> ListManagerOptionsAsync(
        Guid employeeId,
        CancellationToken cancellationToken = default);

    Task<EmployeeDetail> SetRolesAsync(
        Guid callerId,
        Guid employeeId,
        string version,
        IReadOnlyList<Guid>? roleIds,
        CancellationToken cancellationToken = default);

    Task<EmployeeDetail> SetManagerAsync(
        Guid callerId,
        Guid employeeId,
        string version,
        Guid? managerId,
        CancellationToken cancellationToken = default);
}
