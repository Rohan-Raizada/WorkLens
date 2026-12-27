namespace WorkLens.Domain.Entities;

/// <summary>One employee's place in one team. A person can be in several teams.</summary>
public sealed class TeamMembership
{
    public Guid TeamId { get; set; }

    public Guid EmployeeId { get; set; }
}
