namespace WorkLens.Application.Roles;

/// <summary>What an administrator sends to create or change a role.</summary>
public sealed record RoleInput(string? Name, string? Description, IReadOnlyList<string>? PermissionCodes, bool IsSingleHolder = false);
