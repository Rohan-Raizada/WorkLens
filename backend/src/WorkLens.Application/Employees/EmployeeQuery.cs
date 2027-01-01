namespace WorkLens.Application.Employees;

/// <summary>What to look for in the directory. A missing status means active accounts only.</summary>
public sealed record EmployeeQuery(string? Search = null, Guid? TeamId = null, Guid? RoleId = null, string? Status = null)
{
    public Guid? ManagerId { get; init; }

    /// <summary>A field and direction, such as name:desc.</summary>
    public string? Sort { get; init; }

    /// <summary>The only accounts the caller may see; null means all of them.</summary>
    public IReadOnlyList<Guid>? VisibleIds { get; init; }
}
