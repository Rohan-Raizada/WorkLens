namespace WorkLens.Application.Employees;

/// <summary>Which accounts a caller may see in the directory (EMP-01).</summary>
public interface IEmployeeScope
{
    /// <summary>Null when the caller sees everyone.</summary>
    Task<IReadOnlyList<Guid>?> VisibleIdsAsync(Guid callerId, CancellationToken cancellationToken = default);
}
