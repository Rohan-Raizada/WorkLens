using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Domain.Constants;

/// <summary>Permissions that make no sense without another one (EMP-08 rule 4).</summary>
public static class PermissionDependencies
{
    private static readonly Dictionary<string, string> Required = new(StringComparer.Ordinal)
    {
        [P.EmployeesManage] = P.EmployeesView,
        [P.EmployeesExport] = P.EmployeesView,
        [P.ProjectsManage] = P.ProjectsView,
        [P.ProjectsOwn] = P.ProjectsManage,
        [P.ProjectsMembersManage] = P.ProjectsView,
        [P.TasksManage] = P.TasksView,
        [P.TasksAssign] = P.TasksView,
        [P.TasksTransition] = P.TasksView,
        [P.TasksComment] = P.TasksView,
        [P.BlockersResolve] = P.BlockersView,
        [P.ReportsViewAll] = P.ReportsViewTeam,
    };

    public static IReadOnlyList<string> Of(string permission) =>
        Required.TryGetValue(permission, out var needed) ? [needed] : [];
}
