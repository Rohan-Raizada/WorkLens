namespace WorkLens.Application.Employees;

/// <summary>Which accounts a caller may see in the directory (EMP-01).</summary>
public interface IEmployeeScope
{
    /// <summary>Null when the caller sees everyone.</summary>
    Task<IReadOnlyList<Guid>?> VisibleIdsAsync(Guid callerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whose leave, comp-off and timesheets the caller may decide: the people reporting to them,
    /// directly or through others. Those who manage accounts also decide for people with no approver above
    /// them, and a system administrator may decide for anyone else.
    /// </summary>
    Task<IReadOnlyList<Guid>> ApprovableIdsAsync(Guid callerId, CancellationToken cancellationToken = default);
}
