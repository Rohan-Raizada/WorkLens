using WorkLens.Shared.Paging;

namespace WorkLens.Application.Employees;

/// <summary>Employee accounts. Rule violations are raised as <c>DomainException</c>.</summary>
public interface IEmployeeService
{
    Task<PagedResult<EmployeeSummary>> ListAsync(
        PageRequest page,
        EmployeeQuery? query = null,
        CancellationToken cancellationToken = default);

    Task<TemporaryCredential> CreateAsync(
        Guid callerId,
        NewEmployeeInput input,
        CancellationToken cancellationToken = default);

    Task<TemporaryCredential> ResetPasswordAsync(
        Guid callerId,
        Guid employeeId,
        CancellationToken cancellationToken = default);
}
