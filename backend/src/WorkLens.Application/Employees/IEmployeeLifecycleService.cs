namespace WorkLens.Application.Employees;

/// <summary>Editing, deactivating and reactivating accounts (EMP-03).</summary>
public interface IEmployeeLifecycleService
{
    Task<EmployeeDetail> GetAsync(Guid employeeId, CancellationToken cancellationToken = default);

    Task<EmployeeDetail> UpdateAsync(
        Guid callerId,
        Guid employeeId,
        string version,
        EmployeeChanges changes,
        CancellationToken cancellationToken = default);

    Task DeactivateAsync(Guid callerId, Guid employeeId, string version, CancellationToken cancellationToken = default);

    Task<TemporaryCredential> ReactivateAsync(
        Guid callerId,
        Guid employeeId,
        CancellationToken cancellationToken = default);
}
