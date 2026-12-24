namespace WorkLens.Domain.Constants;

/// <summary>A role created on a new database. Administrators may change or delete it afterwards.</summary>
public sealed record StarterRole(string Code, string Name, string Description, IReadOnlyList<string> PermissionCodes);
