namespace WorkLens.Domain.Entities;

/// <summary>Defines whether a role assignment applies across the whole organization or specific offices (decision B12).</summary>
public enum RoleAssignmentScope
{
    Organization = 0,
    SpecificOffices = 1,
}
