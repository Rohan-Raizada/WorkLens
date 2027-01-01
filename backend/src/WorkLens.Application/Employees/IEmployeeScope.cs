namespace WorkLens.Application.Employees;

/// <summary>Which accounts a caller may see in the directory (EMP-01).</summary>
public interface IEmployeeScope
{
    /// <summary>Null when the caller sees everyone.</summary>
    Task<IReadOnlyList<Guid>?> VisibleIdsAsync(Guid callerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whose leave, comp-off and timesheets the caller decides: those who report to them. Where that
    /// manager cannot approve, the next one up does; with nobody up the line, those who manage accounts do.
    /// </summary>
    Task<IReadOnlyList<Guid>> ApprovableIdsAsync(Guid callerId, CancellationToken cancellationToken = default);
}
