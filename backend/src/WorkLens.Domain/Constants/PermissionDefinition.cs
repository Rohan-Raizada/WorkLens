namespace WorkLens.Domain.Constants;

/// <summary>Metadata describing one permission code in the WorkLens authorization catalog.</summary>
public sealed record PermissionDefinition(string Code, string GroupName, string Description);
