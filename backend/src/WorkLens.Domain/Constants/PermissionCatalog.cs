namespace WorkLens.Domain.Constants;

/// <summary>
/// Single source of truth for every permission code checked by endpoints and seeded into the database.
/// Roles are created by administrators in the role editor (EMP-08); only this catalog is fixed in code.
/// </summary>
public static class PermissionCatalog
{
    public const string EmployeesView = "employees.view";
    public const string EmployeesManage = "employees.manage";
    public const string EmployeesExport = "employees.export";
    public const string RolesManage = "roles.manage";
    public const string TeamsManage = "teams.manage";
    public const string ProfileEdit = "profile.edit";

    public const string ProjectsView = "projects.view";
    public const string ProjectsManage = "projects.manage";
    public const string ProjectsOwn = "projects.own";
    public const string ProjectsMembersManage = "projects.members.manage";

    public const string TasksView = "tasks.view";
    public const string TasksManage = "tasks.manage";
    public const string TasksAssign = "tasks.assign";
    public const string TasksTransition = "tasks.transition";
    public const string TasksComment = "tasks.comment";

    public const string WorkLogsCreate = "worklogs.create";
    public const string WorkLogsView = "worklogs.view";
    public const string WorkLogsEdit = "worklogs.edit";

    public const string CategoriesManage = "categories.manage";
    public const string ActivityTypesManage = "activitytypes.manage";
    public const string SettingsManage = "settings.manage";
    public const string OfficesManage = "offices.manage";
    public const string LeaveTypesManage = "leavetypes.manage";
    public const string BlockerTypesManage = "blockertypes.manage";
    public const string TemplatesManage = "templates.manage";

    public const string EventsView = "events.view";
    public const string EventsManage = "events.manage";
    public const string EventsRegister = "events.register";
    public const string EventsAttendanceMark = "events.attendance.mark";

    public const string HolidaysManage = "holidays.manage";
    public const string LeavesApply = "leaves.apply";
    public const string LeavesApprove = "leaves.approve";
    public const string LeavesBalanceView = "leaves.balance.view";
    public const string LeavesUncounted = "leaves.uncounted";

    public const string BlockersRaise = "blockers.raise";
    public const string BlockersView = "blockers.view";
    public const string BlockersResolve = "blockers.resolve";

    public const string TimesheetsSubmit = "timesheets.submit";
    public const string TimesheetsApprove = "timesheets.approve";
    public const string TimesheetsUnlock = "timesheets.unlock";
    public const string TimesheetsCorrectionRequest = "timesheets.correction.request";
    public const string TimesheetsCorrectionDecide = "timesheets.correction.decide";

    public const string ReportsViewSelf = "reports.view.self";
    public const string ReportsViewTeam = "reports.view.team";
    public const string ReportsViewAll = "reports.view.all";
    public const string ReportsExport = "reports.export";

    public const string AuditView = "audit.view";
    public const string NotificationsView = "notifications.view";
    public const string NotificationsManage = "notifications.manage";
    public const string OperationsOutboxManage = "ops.outbox.manage";

    /// <summary>Every signed-in employee has these, whatever their roles say.</summary>
    public static IReadOnlyList<string> AlwaysGranted { get; } = [ProfileEdit, EventsView, NotificationsView, ReportsExport];

    /// <summary>
    /// Whether a role can turn this on or off. The others are always granted, or nothing checks them yet.
    /// </summary>
    public static bool IsChoosable(string code) => !AlwaysGranted.Contains(code, StringComparer.Ordinal)
        && code is not (EmployeesExport or TemplatesManage or LeavesBalanceView or TimesheetsCorrectionRequest
            or TimesheetsCorrectionDecide or NotificationsManage or OperationsOutboxManage);

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(EmployeesView, "Employees", "View employees within scope."),
        new(EmployeesManage, "Employees", "Create, edit, deactivate, and reactivate employees."),
        new(EmployeesExport, "Employees", "Export employee directory data."),
        new(RolesManage, "Roles", "Create, edit, clone, and delete roles."),
        new(TeamsManage, "Teams", "Create, edit, and manage team memberships."),
        new(ProfileEdit, "Profile", "Edit own profile details."),

        new(ProjectsView, "Projects", "View projects within scope."),
        new(ProjectsManage, "Projects", "Create, edit, and update project status."),
        new(ProjectsOwn, "Projects", "Can be chosen as a project's owner."),
        new(ProjectsMembersManage, "Projects", "Add and remove project members."),

        new(TasksView, "Tasks", "View tasks within scope."),
        new(TasksManage, "Tasks", "Create and edit tasks."),
        new(TasksAssign, "Tasks", "Assign and reassign tasks."),
        new(TasksTransition, "Tasks", "Move tasks between allowed statuses."),
        new(TasksComment, "Tasks", "Post comments on tasks."),

        new(WorkLogsCreate, "Work Logs", "Create personal work logs."),
        new(WorkLogsView, "Work Logs", "View work logs within scope."),
        new(WorkLogsEdit, "Work Logs", "Edit and delete personal work logs within the edit window."),

        new(CategoriesManage, "Configuration", "Manage work categories."),
        new(ActivityTypesManage, "Configuration", "Manage activity types."),
        new(SettingsManage, "Configuration", "Manage system settings."),
        new(OfficesManage, "Configuration", "Manage offices and working calendars."),
        new(LeaveTypesManage, "Configuration", "Manage leave types and entitlements."),
        new(BlockerTypesManage, "Configuration", "Manage blocker types."),
        new(TemplatesManage, "Configuration", "Manage shared recurring meeting templates."),

        new(EventsView, "Events", "View company events."),
        new(EventsManage, "Events", "Create, edit, reschedule, and cancel company events."),
        new(EventsRegister, "Events", "Register for or opt out of optional events."),
        new(EventsAttendanceMark, "Events", "Mark attendance for company events."),

        new(HolidaysManage, "Leave", "Manage office holiday calendars."),
        new(LeavesApply, "Leave", "Submit personal leave requests."),
        new(LeavesApprove, "Leave", "Approve or reject team leave requests."),
        new(LeavesBalanceView, "Leave", "View leave balances within scope."),
        new(LeavesUncounted, "Leave", "Own leave is not counted against a balance, and comp-off does not apply."),

        new(BlockersRaise, "Blockers", "Raise blockers on tasks or work."),
        new(BlockersView, "Blockers", "View blockers within scope."),
        new(BlockersResolve, "Blockers", "Resolve blockers and restore blocked tasks."),

        new(TimesheetsSubmit, "Timesheets", "View and submit weekly timesheets."),
        new(TimesheetsApprove, "Timesheets", "Approve or return team timesheets."),
        new(TimesheetsUnlock, "Timesheets", "Unlock approved team timesheets with a reason."),
        new(TimesheetsCorrectionRequest, "Timesheets", "Request corrections on approved timesheets."),
        new(TimesheetsCorrectionDecide, "Timesheets", "Approve or reject timesheet correction requests."),

        new(ReportsViewSelf, "Reports", "View personal reports."),
        new(ReportsViewTeam, "Reports", "View team reports."),
        new(ReportsViewAll, "Reports", "View organization-wide reports."),
        new(ReportsExport, "Reports", "Export authorized reports."),

        new(AuditView, "Administration", "View the audit log."),
        new(NotificationsView, "Notifications", "View personal notifications."),
        new(NotificationsManage, "Notifications", "Manage notification settings."),
        new(OperationsOutboxManage, "Administration", "Inspect and retry failed outbox messages."),
    ];
}
