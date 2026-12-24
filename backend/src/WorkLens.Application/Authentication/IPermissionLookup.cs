namespace WorkLens.Application.Authentication;

/// <summary>Resolves an employee's current active state, permission version, and union of granted permissions.</summary>
public interface IPermissionLookup
{
    Task<EmployeeAccessSnapshot?> GetAccessSnapshotAsync(Guid employeeId, CancellationToken cancellationToken = default);

    void InvalidateEmployee(Guid employeeId);
}
