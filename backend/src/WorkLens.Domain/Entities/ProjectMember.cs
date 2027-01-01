using WorkLens.Domain.Common;

namespace WorkLens.Domain.Entities;

/// <summary>One period somebody spent on a project. Leaving closes the period; history is kept.</summary>
public sealed class ProjectMember : AuditableEntityBase
{
    public required Guid ProjectId { get; init; }

    public required Guid EmployeeId { get; init; }

    public required DateOnly JoinedOn { get; init; }

    public DateOnly? LeftOn { get; set; }
}
