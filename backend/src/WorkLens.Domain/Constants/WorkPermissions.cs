using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Domain.Constants;

/// <summary>
/// Everyday work permissions. Whoever manages accounts may hand these out, and reset the password of
/// someone who holds them, without holding them. Administrative permissions are never on this list.
/// </summary>
public static class WorkPermissions
{
    public static IReadOnlySet<string> All { get; } = new HashSet<string>(StringComparer.Ordinal)
    {
        P.TasksManage,
        P.TasksAssign,
        P.TasksTransition,
        P.TasksComment,
        P.BlockersResolve,
        P.LeavesApprove,
        P.TimesheetsApprove,
        P.TimesheetsUnlock,
    };
}
