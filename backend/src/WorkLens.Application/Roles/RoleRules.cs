using WorkLens.Domain.Constants;
using WorkLens.Shared;

namespace WorkLens.Application.Roles;

/// <summary>Checks a role's input before anything is read or written (EMP-08 rules 2 to 4).</summary>
public static class RoleRules
{
    public const string NameField = "name";
    public const string DescriptionField = "description";
    public const string PermissionsField = "permissionCodes";
    public const int MinNameLength = 3;
    public const int MaxNameLength = 50;
    public const int MaxDescriptionLength = 250;
    public const int MaxRoles = 50;

    private const string LengthCode = "LENGTH";

    /// <summary>Returns the input trimmed and with duplicate permissions removed.</summary>
    public static RoleInput Validate(RoleInput input)
    {
        var name = (input.Name ?? string.Empty).Trim();
        var description = (input.Description ?? string.Empty).Trim();
        var permissions = (input.PermissionCodes ?? []).Distinct(StringComparer.Ordinal).ToList();

        CheckLength(NameField, name.Length, MinNameLength, MaxNameLength);
        CheckLength(DescriptionField, description.Length, 0, MaxDescriptionLength);
        CheckPermissions(permissions);
        return new RoleInput(name, description, permissions, input.IsSingleHolder);
    }

    private static void CheckLength(string field, int length, int minimum, int maximum)
    {
        if (length < minimum || length > maximum)
        {
            throw Failure(ErrorCodes.ValidationFailed, field, [LengthCode]);
        }
    }

    private static void CheckPermissions(List<string> permissions)
    {
        if (permissions.Count == 0)
        {
            throw new DomainException(ErrorCodes.RolePermissionsRequired);
        }

        var known = PermissionCatalog.All.Select(definition => definition.Code).ToHashSet(StringComparer.Ordinal);
        ThrowIfAny(ErrorCodes.RolePermissionInvalid, permissions.Where(code => !known.Contains(code)));

        var missing = permissions.SelectMany(PermissionDependencies.Of)
            .Where(needed => !permissions.Contains(needed, StringComparer.Ordinal));
        ThrowIfAny(ErrorCodes.RolePermissionDependencyMissing, missing);
    }

    private static void ThrowIfAny(string errorCode, IEnumerable<string> offending)
    {
        var codes = offending.Distinct(StringComparer.Ordinal).ToList();
        if (codes.Count > 0)
        {
            throw Failure(errorCode, PermissionsField, codes);
        }
    }

    private static DomainException Failure(string errorCode, string field, IReadOnlyList<string> codes) =>
        DomainException.ForField(errorCode, field, codes);
}
