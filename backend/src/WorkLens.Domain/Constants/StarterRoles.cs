using P = WorkLens.Domain.Constants.PermissionCatalog;

namespace WorkLens.Domain.Constants;

/// <summary>Starting bundles from the permission matrix in docs/03. The code never changes after creation.</summary>
public static class StarterRoles
{
    private static readonly string[] Everyone = [P.ProfileEdit, P.EventsView, P.NotificationsView, P.ReportsExport];

    private static readonly string[] TimeKeeping =
        [P.WorkLogsCreate, P.WorkLogsView, P.WorkLogsEdit, P.EventsRegister, P.LeavesApply, P.BlockersRaise, P.TimesheetsSubmit, P.ReportsViewSelf];

    public static IReadOnlyList<StarterRole> All { get; } =
    [
        new("developer", "Developer", "Logs time, works on tasks and raises blockers.",
        [
            .. Everyone, .. TimeKeeping,
            P.ProjectsView, P.TasksView, P.TasksManage, P.TasksAssign, P.TasksTransition, P.TasksComment,
            P.BlockersView, P.BlockersResolve, P.EventsAttendanceMark,
        ]),
        new("manager", "Manager", "Leads a team and its projects.",
        [
            .. Everyone, .. TimeKeeping,
            P.EmployeesView, P.ProjectsView, P.ProjectsManage, P.ProjectsOwn, P.ProjectsMembersManage,
            P.TasksView, P.TasksManage, P.TasksAssign, P.TasksTransition, P.TasksComment,
            P.BlockersView, P.BlockersResolve, P.LeavesApprove, P.TimesheetsApprove, P.TimesheetsUnlock,
            P.ReportsViewTeam,
        ]),
        new("admin-hr", "Admin/HR", "Manages people, settings and company events.",
        [
            .. Everyone, .. TimeKeeping,
            P.EmployeesView, P.EmployeesManage, P.RolesManage, P.TeamsManage,
            P.ProjectsView, P.ProjectsManage, P.ProjectsOwn, P.ProjectsMembersManage, P.TasksView, P.BlockersView,
            P.CategoriesManage, P.ActivityTypesManage, P.SettingsManage, P.OfficesManage,
            P.LeaveTypesManage, P.BlockerTypesManage, P.HolidaysManage,
            P.EventsManage, P.EventsAttendanceMark, P.ReportsViewTeam, P.ReportsViewAll, P.AuditView,
            P.LeavesApprove, P.TimesheetsApprove,
        ]),
        new("reviewer", "Reviewer", "Read-only access to reports and records.",
        [
            .. Everyone,
            P.EmployeesView, P.ProjectsView, P.TasksView, P.WorkLogsView, P.BlockersView,
            P.ReportsViewTeam, P.ReportsViewAll, P.AuditView,
        ]),
    ];
}
