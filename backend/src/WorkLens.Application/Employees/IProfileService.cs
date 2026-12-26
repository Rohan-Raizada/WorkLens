namespace WorkLens.Application.Employees;

/// <summary>A signed-in person's own record (EMP-06).</summary>
public interface IProfileService
{
    Task<Profile> GetAsync(Guid employeeId, CancellationToken cancellationToken = default);

    Task<Profile> UpdateAsync(
        Guid employeeId,
        string version,
        ProfileChanges changes,
        CancellationToken cancellationToken = default);
}
