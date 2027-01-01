namespace WorkLens.Shared;

/// <summary>Single source of truth mapping every <see cref="ErrorCodes"/> value to ProblemDetails metadata.</summary>
public static class ErrorCatalog
{
    private const int StatusBadRequest = 400;
    private const int StatusUnauthorized = 401;
    private const int StatusForbidden = 403;
    private const int StatusNotFound = 404;
    private const int StatusConflict = 409;
    private const int StatusUnsupportedMediaType = 415;
    private const int StatusUnprocessableEntity = 422;
    private const int StatusPreconditionRequired = 428;
    private const int StatusTooManyRequests = 429;
    private const int StatusInternalServerError = 500;

    private static readonly Dictionary<string, ErrorCatalogEntry> Entries = CreateEntries();

    public static IReadOnlyCollection<ErrorCatalogEntry> All => Entries.Values;

    public static ErrorCatalogEntry Resolve(string errorCode)
    {
        return Entries.TryGetValue(errorCode, out var entry)
            ? entry
            : Entries[ErrorCodes.InternalError];
    }

    private static Dictionary<string, ErrorCatalogEntry> CreateEntries()
    {
        ErrorCatalogEntry[] items =
        [
            new() { Code = ErrorCodes.InternalError, HttpStatus = StatusInternalServerError, Title = "Internal server error", TypeSlug = "internal-error", Detail = "An unexpected error occurred." },
            new() { Code = ErrorCodes.ValidationFailed, HttpStatus = StatusUnprocessableEntity, Title = "Validation failed", TypeSlug = "validation-failed", Detail = "One or more fields are invalid." },
            new() { Code = ErrorCodes.MalformedRequest, HttpStatus = StatusBadRequest, Title = "Malformed request", TypeSlug = "malformed-request", Detail = "The request could not be parsed." },
            new() { Code = ErrorCodes.UnsupportedMediaType, HttpStatus = StatusUnsupportedMediaType, Title = "Unsupported media type", TypeSlug = "unsupported-media-type", Detail = "The request content type is not supported." },
            new() { Code = ErrorCodes.RouteNotFound, HttpStatus = StatusNotFound, Title = "Route not found", TypeSlug = "route-not-found", Detail = "The requested endpoint does not exist." },
            new() { Code = ErrorCodes.ResourceNotFound, HttpStatus = StatusNotFound, Title = "Resource not found", TypeSlug = "resource-not-found", Detail = "The requested resource was not found." },
            new() { Code = ErrorCodes.ConcurrencyConflict, HttpStatus = StatusConflict, Title = "Concurrency conflict", TypeSlug = "concurrency-conflict", Detail = "The resource was modified by someone else." },
            new() { Code = ErrorCodes.PreconditionRequired, HttpStatus = StatusPreconditionRequired, Title = "Precondition required", TypeSlug = "precondition-required", Detail = "An If-Match header with the current version is required." },
            new() { Code = ErrorCodes.Unauthorized, HttpStatus = StatusUnauthorized, Title = "Unauthorized", TypeSlug = "unauthorized", Detail = "Authentication is required to access this resource." },
            new() { Code = ErrorCodes.Forbidden, HttpStatus = StatusForbidden, Title = "Forbidden", TypeSlug = "forbidden", Detail = "You do not have permission to perform this action." },
            new() { Code = ErrorCodes.UnknownField, HttpStatus = StatusUnprocessableEntity, Title = "Unknown field", TypeSlug = "unknown-field", Detail = "The request contains an unexpected field." },
            new() { Code = ErrorCodes.PageSizeTooLarge, HttpStatus = StatusUnprocessableEntity, Title = "Page size too large", TypeSlug = "page-size-too-large", Detail = "The requested page size exceeds the maximum allowed limit." },
            new() { Code = ErrorCodes.SortFieldInvalid, HttpStatus = StatusUnprocessableEntity, Title = "Invalid sort field", TypeSlug = "sort-field-invalid", Detail = "The requested sort field is not supported for this resource." },
            new() { Code = ErrorCodes.FilterFieldInvalid, HttpStatus = StatusUnprocessableEntity, Title = "Invalid filter field", TypeSlug = "filter-field-invalid", Detail = "The requested filter field is not supported for this resource." },
            new() { Code = ErrorCodes.FilterOperatorInvalid, HttpStatus = StatusUnprocessableEntity, Title = "Invalid filter operator", TypeSlug = "filter-operator-invalid", Detail = "The requested filter operator is not supported." },
            new() { Code = ErrorCodes.InvalidCursor, HttpStatus = StatusUnprocessableEntity, Title = "Invalid cursor", TypeSlug = "invalid-cursor", Detail = "The pagination cursor is invalid or has been modified." },
            new() { Code = ErrorCodes.AuthInvalidCredentials, HttpStatus = StatusUnauthorized, Title = "Authentication failed", TypeSlug = "invalid-credentials", Detail = "Email or password is incorrect, or the account is unavailable." },
            new() { Code = ErrorCodes.AuthRefreshInvalid, HttpStatus = StatusUnauthorized, Title = "Session expired", TypeSlug = "refresh-invalid", Detail = "Your session is no longer valid. Please sign in again." },
            new() { Code = ErrorCodes.AuthRefreshReused, HttpStatus = StatusUnauthorized, Title = "Session revoked", TypeSlug = "refresh-reused", Detail = "This session was revoked for security reasons. Please sign in again." },
            new() { Code = ErrorCodes.AuthRefreshRace, HttpStatus = StatusConflict, Title = "Session refresh in progress", TypeSlug = "refresh-race", Detail = "Your session was just refreshed. Please retry." },
            new() { Code = ErrorCodes.AuthClientHeaderMissing, HttpStatus = StatusBadRequest, Title = "Missing client header", TypeSlug = "client-header-missing", Detail = "The required X-WL-Client header is missing." },
            new() { Code = ErrorCodes.AuthTokenStale, HttpStatus = StatusUnauthorized, Title = "Permissions changed", TypeSlug = "token-stale", Detail = "Your permissions changed. Please refresh your session." },
            new() { Code = ErrorCodes.AuthPasswordChangeRequired, HttpStatus = StatusForbidden, Title = "Password change required", TypeSlug = "password-change-required", Detail = "You must change your temporary password before continuing." },
            new() { Code = ErrorCodes.AuthCurrentPasswordInvalid, HttpStatus = StatusBadRequest, Title = "Current password is wrong", TypeSlug = "current-password-invalid", Detail = "The current password is not correct." },
            new() { Code = ErrorCodes.AuthPasswordPolicyViolation, HttpStatus = StatusBadRequest, Title = "Password not accepted", TypeSlug = "password-policy", Detail = "The new password does not meet the password rules." },
            new() { Code = ErrorCodes.AuthPasswordUnchanged, HttpStatus = StatusBadRequest, Title = "Password unchanged", TypeSlug = "password-unchanged", Detail = "The new password must differ from the current one." },
            new() { Code = ErrorCodes.AuthPasswordReused, HttpStatus = StatusBadRequest, Title = "Password used before", TypeSlug = "password-reused", Detail = "Choose a password you have not used recently." },
            new() { Code = ErrorCodes.AuthRateLimited, HttpStatus = StatusTooManyRequests, Title = "Too many attempts", TypeSlug = "rate-limited", Detail = "Too many attempts. Please wait before trying again." },
            new() { Code = ErrorCodes.RoleNotFound, HttpStatus = StatusNotFound, Title = "Role not found", TypeSlug = "role-not-found", Detail = "The role does not exist." },
            new() { Code = ErrorCodes.RoleNameDuplicate, HttpStatus = StatusBadRequest, Title = "Role name taken", TypeSlug = "role-name-duplicate", Detail = "Another role already has this name." },
            new() { Code = ErrorCodes.RolePermissionsRequired, HttpStatus = StatusBadRequest, Title = "No permissions", TypeSlug = "role-permissions-required", Detail = "A role needs at least one permission." },
            new() { Code = ErrorCodes.RolePermissionInvalid, HttpStatus = StatusBadRequest, Title = "Unknown permission", TypeSlug = "role-permission-invalid", Detail = "A permission code is not recognised." },
            new() { Code = ErrorCodes.RolePermissionDependencyMissing, HttpStatus = StatusUnprocessableEntity, Title = "Required permission missing", TypeSlug = "role-permission-dependency", Detail = "A permission needs another one that is not selected." },
            new() { Code = ErrorCodes.RoleCannotGrantUnheld, HttpStatus = StatusForbidden, Title = "Cannot grant", TypeSlug = "role-cannot-grant-unheld", Detail = "You cannot grant a permission you do not hold." },
            new() { Code = ErrorCodes.RoleSystemProtected, HttpStatus = StatusConflict, Title = "Protected role", TypeSlug = "role-system-protected", Detail = "This role cannot be changed or deleted." },
            new() { Code = ErrorCodes.RoleInUse, HttpStatus = StatusConflict, Title = "Role in use", TypeSlug = "role-in-use", Detail = "Remove the role from everyone before deleting it." },
            new() { Code = ErrorCodes.RoleLastRoleManager, HttpStatus = StatusConflict, Title = "Last role manager", TypeSlug = "role-last-manager", Detail = "Somebody active must still be able to manage roles." },
            new() { Code = ErrorCodes.RoleLimitReached, HttpStatus = StatusConflict, Title = "Too many roles", TypeSlug = "role-limit-reached", Detail = "The maximum number of roles has been reached." },
            new() { Code = ErrorCodes.EmpEmailDuplicate, HttpStatus = StatusConflict, Title = "Email taken", TypeSlug = "emp-email-duplicate", Detail = "An employee with this email already exists." },
            new() { Code = ErrorCodes.EmpRoleInvalid, HttpStatus = StatusBadRequest, Title = "Unknown role", TypeSlug = "emp-role-invalid", Detail = "A selected role does not exist." },
            new() { Code = ErrorCodes.EmpJoiningDateInvalid, HttpStatus = StatusBadRequest, Title = "Joining date out of range", TypeSlug = "emp-joining-date", Detail = "The joining date is out of range." },
            new() { Code = ErrorCodes.EmpCannotResetSelf, HttpStatus = StatusConflict, Title = "Use change password", TypeSlug = "emp-cannot-reset-self", Detail = "Change your own password on the password screen." },
            new() { Code = ErrorCodes.RoleScopeExceedsCaller, HttpStatus = StatusForbidden, Title = "Access exceeds yours", TypeSlug = "role-scope-exceeds", Detail = "You cannot act on access you do not hold yourself." },
            new() { Code = ErrorCodes.EmpCannotDeactivateSelf, HttpStatus = StatusConflict, Title = "Not your own account", TypeSlug = "emp-cannot-deactivate-self", Detail = "You cannot deactivate your own account." },
            new() { Code = ErrorCodes.EmpLastAdmin, HttpStatus = StatusConflict, Title = "Last account manager", TypeSlug = "emp-last-admin", Detail = "Somebody active must still be able to manage accounts." },
            new() { Code = ErrorCodes.EmpNotInactive, HttpStatus = StatusConflict, Title = "Account is active", TypeSlug = "emp-not-inactive", Detail = "Only an inactive account can be reactivated." },
            new() { Code = ErrorCodes.EmpNotActive, HttpStatus = StatusConflict, Title = "Account is inactive", TypeSlug = "emp-not-active", Detail = "Reactivate the account first." },
            new() { Code = ErrorCodes.EmpRolesRequired, HttpStatus = StatusBadRequest, Title = "Roles are required", TypeSlug = "emp-roles-required", Detail = "At least one role is required." },
            new() { Code = ErrorCodes.EmpOneRole, HttpStatus = StatusBadRequest, Title = "One role only", TypeSlug = "emp-one-role", Detail = "An employee has exactly one role." },
            new() { Code = ErrorCodes.EmpRoleTaken, HttpStatus = StatusConflict, Title = "Role already filled", TypeSlug = "emp-role-taken", Detail = "Only one person can hold that role, and somebody already does." },
            new() { Code = ErrorCodes.EmpCannotChangeOwnRoles, HttpStatus = StatusConflict, Title = "Not your own roles", TypeSlug = "emp-cannot-change-own-roles", Detail = "You cannot change your own roles." },
            new() { Code = ErrorCodes.EmpManagerInvalid, HttpStatus = StatusBadRequest, Title = "Manager is invalid", TypeSlug = "emp-manager-invalid", Detail = "Choose another active employee." },
            new() { Code = ErrorCodes.EmpManagerCycle, HttpStatus = StatusConflict, Title = "Reporting loop", TypeSlug = "emp-manager-cycle", Detail = "This would create a reporting loop." },
            new() { Code = ErrorCodes.EmpHasActiveReports, HttpStatus = StatusConflict, Title = "Has direct reports", TypeSlug = "emp-has-active-reports", Detail = "Give their reports another manager first." },
        ];

        return items.Concat(ConfigurationEntries()).Concat(ProjectEntries()).Concat(CalendarEntries()).Concat(TeamEntries()).ToDictionary(entry => entry.Code, StringComparer.Ordinal);
    }

    private static ErrorCatalogEntry[] ProjectEntries() =>
    [
        new() { Code = ErrorCodes.PrjInvalidTransition, HttpStatus = StatusConflict, Title = "Status change not allowed", TypeSlug = "prj-invalid-transition", Detail = "The project cannot move to that status." },
        new() { Code = ErrorCodes.PrjReasonRequired, HttpStatus = StatusBadRequest, Title = "Reason required", TypeSlug = "prj-reason-required", Detail = "Give a reason for reopening the project." },
        new() { Code = ErrorCodes.PrjReadOnly, HttpStatus = StatusConflict, Title = "Project is read only", TypeSlug = "prj-read-only", Detail = "Its status does not allow this change." },
        new() { Code = ErrorCodes.PrjNameDuplicate, HttpStatus = StatusConflict, Title = "Name already used", TypeSlug = "prj-name-duplicate", Detail = "Another project has this name." },
        new() { Code = ErrorCodes.PrjCodeDuplicate, HttpStatus = StatusConflict, Title = "Code already used", TypeSlug = "prj-code-duplicate", Detail = "Another project has this code." },
        new() { Code = ErrorCodes.PrjDatesInvalid, HttpStatus = StatusBadRequest, Title = "Dates are invalid", TypeSlug = "prj-dates-invalid", Detail = "The end date cannot be before the start date." },
        new() { Code = ErrorCodes.PrjOwnerNotAllowed, HttpStatus = StatusBadRequest, Title = "Owner not allowed", TypeSlug = "prj-owner-not-allowed", Detail = "That person cannot own this project." },
        new() { Code = ErrorCodes.PrjMemberInvalid, HttpStatus = StatusBadRequest, Title = "Member not allowed", TypeSlug = "prj-member-invalid", Detail = "Choose active employees, at most 50 at a time." },
        new() { Code = ErrorCodes.PrjMemberLimit, HttpStatus = StatusBadRequest, Title = "Project is full", TypeSlug = "prj-member-limit", Detail = "A project has at most 200 members." },
        new() { Code = ErrorCodes.PrjOwnerRemoval, HttpStatus = StatusConflict, Title = "Owner cannot be removed", TypeSlug = "prj-owner-removal", Detail = "Hand the project to another owner first." },
    ];

    private static ErrorCatalogEntry[] TeamEntries() =>
    [
        new() { Code = ErrorCodes.TeamNameDuplicate, HttpStatus = StatusConflict, Title = "Name already used", TypeSlug = "team-name-duplicate", Detail = "Another team has that name." },
        new() { Code = ErrorCodes.TeamLeadInvalid, HttpStatus = StatusBadRequest, Title = "Lead is invalid", TypeSlug = "team-lead-invalid", Detail = "The lead must be an active employee of an active team." },
        new() { Code = ErrorCodes.TeamHasMembers, HttpStatus = StatusConflict, Title = "Team has members", TypeSlug = "team-has-members", Detail = "Remove the members before deactivating the team." },
        new() { Code = ErrorCodes.TeamMemberInvalid, HttpStatus = StatusBadRequest, Title = "Member is invalid", TypeSlug = "team-member-invalid", Detail = "Only active employees can join a team." },
        new() { Code = ErrorCodes.EmpTeamInvalid, HttpStatus = StatusBadRequest, Title = "Team is invalid", TypeSlug = "emp-team-invalid", Detail = "Choose an active team." },
    ];

    private static ErrorCatalogEntry[] CalendarEntries() =>
    [
        new() { Code = ErrorCodes.InvalidState, HttpStatus = StatusConflict, Title = "Not allowed now", TypeSlug = "invalid-state", Detail = "That change is not allowed in the current state." },
        new() { Code = ErrorCodes.TaskInvalidTransition, HttpStatus = StatusConflict, Title = "Status change not allowed", TypeSlug = "task-invalid-transition", Detail = "The task cannot move to that status." },
        new() { Code = ErrorCodes.LeaveOverlap, HttpStatus = StatusConflict, Title = "Dates overlap", TypeSlug = "leave-overlap", Detail = "You already have leave on some of these dates." },
        new() { Code = ErrorCodes.LeaveBalanceTooLow, HttpStatus = StatusConflict, Title = "Not enough balance", TypeSlug = "leave-balance-too-low", Detail = "There is not enough leave balance." },
        new() { Code = ErrorCodes.TimesheetLocked, HttpStatus = StatusConflict, Title = "Week is locked", TypeSlug = "timesheet-locked", Detail = "The timesheet for that week is approved." },
        new() { Code = ErrorCodes.EventFull, HttpStatus = StatusConflict, Title = "Event is full", TypeSlug = "event-full", Detail = "There are no places left." },
        new() { Code = ErrorCodes.AuthResetLinkInvalid, HttpStatus = StatusBadRequest, Title = "Link is not valid", TypeSlug = "auth-reset-link-invalid", Detail = "The link has expired or was already used." },
        new() { Code = ErrorCodes.EventMandatory, HttpStatus = StatusConflict, Title = "Event is mandatory", TypeSlug = "event-mandatory", Detail = "You cannot withdraw from a mandatory event." },
        new() { Code = ErrorCodes.WorklogDailyLimit, HttpStatus = StatusUnprocessableEntity, Title = "Daily limit exceeded", TypeSlug = "worklog-daily-limit-exceeded", Detail = "That would go over the daily hour limit." },
        new() { Code = ErrorCodes.WorklogEditWindow, HttpStatus = StatusUnprocessableEntity, Title = "Too old to change", TypeSlug = "worklog-edit-window-closed", Detail = "That date is outside the editing window." },
        new() { Code = ErrorCodes.WorklogOnLeaveDay, HttpStatus = StatusUnprocessableEntity, Title = "On leave that day", TypeSlug = "worklog-on-leave-day", Detail = "You have approved leave on that date." },
        new() { Code = ErrorCodes.WorklogNonWorkingDay, HttpStatus = StatusUnprocessableEntity, Title = "Not a working day", TypeSlug = "worklog-non-working-day", Detail = "Give a reason for working on a holiday or weekly off." },
        new() { Code = ErrorCodes.WorklogHolidayFlagInvalid, HttpStatus = StatusUnprocessableEntity, Title = "A working day", TypeSlug = "worklog-working-holiday-flag-invalid", Detail = "That date is a working day, so leave the reason empty." },
        new() { Code = ErrorCodes.LeaveConflictsWithWorklogs, HttpStatus = StatusUnprocessableEntity, Title = "Time already logged", TypeSlug = "leave-conflicts-with-worklogs", Detail = "Time is logged on some of these days. Delete it first." },
        new() { Code = ErrorCodes.LeavePeriodLocked, HttpStatus = StatusUnprocessableEntity, Title = "Week is locked", TypeSlug = "leave-period-locked", Detail = "The timesheet for that week is submitted or approved." },
        new() { Code = ErrorCodes.RangeTooLarge, HttpStatus = StatusBadRequest, Title = "Range is too large", TypeSlug = "range-too-large", Detail = "Ask for at most 366 days." },
        new() { Code = ErrorCodes.WeekOffInvalid, HttpStatus = StatusUnprocessableEntity, Title = "Week-offs are invalid", TypeSlug = "weekoff-invalid", Detail = "Choose one to three different days." },
        new() { Code = ErrorCodes.SettingEffectiveDateInPast, HttpStatus = StatusUnprocessableEntity, Title = "Date is in the past", TypeSlug = "setting-effective-date-in-past", Detail = "The change cannot start before this week." },
        new() { Code = ErrorCodes.HolidayDuplicateDate, HttpStatus = StatusConflict, Title = "Date already used", TypeSlug = "holiday-duplicate-date", Detail = "This office already has a holiday on that date." },
        new() { Code = ErrorCodes.HolidayDateOutOfYear, HttpStatus = StatusUnprocessableEntity, Title = "Date is outside the year", TypeSlug = "holiday-date-out-of-year", Detail = "Pick a date in the selected year." },
        new() { Code = ErrorCodes.HolidayNameInvalid, HttpStatus = StatusUnprocessableEntity, Title = "Name is invalid", TypeSlug = "holiday-name-invalid", Detail = "Use 2 to 100 characters." },
        new() { Code = ErrorCodes.HolidayYearInvalid, HttpStatus = StatusBadRequest, Title = "Year is invalid", TypeSlug = "holiday-year-invalid", Detail = "Choose a year from 2000 to 2100." },
        new() { Code = ErrorCodes.HolidayTooOld, HttpStatus = StatusUnprocessableEntity, Title = "Holiday is too old", TypeSlug = "holiday-too-old", Detail = "Holidays more than a year old cannot be changed." },
        new() { Code = ErrorCodes.OfficeInactive, HttpStatus = StatusUnprocessableEntity, Title = "Office is inactive", TypeSlug = "office-inactive", Detail = "Choose an active office." },
    ];

    private static ErrorCatalogEntry[] ConfigurationEntries() =>
    [
        new() { Code = ErrorCodes.LeaveTypeCodeExists, HttpStatus = StatusConflict, Title = "Leave type already exists", TypeSlug = "leave-type-code-exists", Detail = "Another leave type has this code or name." },
        new() { Code = ErrorCodes.LeaveTypeFlagsConflict, HttpStatus = StatusUnprocessableEntity, Title = "Settings do not fit", TypeSlug = "leave-type-flags-conflict", Detail = "These settings do not fit the behaviour of the leave type." },
        new() { Code = ErrorCodes.LeaveTypeCompOffExists, HttpStatus = StatusConflict, Title = "Comp-off already exists", TypeSlug = "leave-type-comp-off-exists", Detail = "There is already an active comp-off type." },
        new() { Code = ErrorCodes.BlockerTypeCodeExists, HttpStatus = StatusConflict, Title = "Blocker type already exists", TypeSlug = "blocker-type-code-exists", Detail = "Another blocker type has this code or name." },
        new() { Code = ErrorCodes.ReorderSetMismatch, HttpStatus = StatusUnprocessableEntity, Title = "List is out of date", TypeSlug = "reorder-set-mismatch", Detail = "The order must name every item once. Reload and try again." },
        new() { Code = ErrorCodes.EmpOfficeInvalid, HttpStatus = StatusBadRequest, Title = "Office is invalid", TypeSlug = "emp-office-invalid", Detail = "Choose an active office." },
        new() { Code = ErrorCodes.TimezoneInvalid, HttpStatus = StatusBadRequest, Title = "Unknown time zone", TypeSlug = "timezone-invalid", Detail = "Choose a time zone from the list." },
        new() { Code = ErrorCodes.OfficeCodeExists, HttpStatus = StatusConflict, Title = "Code already used", TypeSlug = "office-code-exists", Detail = "Another office has this code." },
        new() { Code = ErrorCodes.OfficeNameExists, HttpStatus = StatusConflict, Title = "Name already used", TypeSlug = "office-name-exists", Detail = "Another office has this name." },
        new() { Code = ErrorCodes.OfficeTimezoneLocked, HttpStatus = StatusConflict, Title = "Time zone is fixed", TypeSlug = "office-timezone-locked", Detail = "People already belong to this office." },
        new() { Code = ErrorCodes.OfficeInUse, HttpStatus = StatusConflict, Title = "Office in use", TypeSlug = "office-in-use", Detail = "Move its employees to another office first." },
        new() { Code = ErrorCodes.LastActiveOffice, HttpStatus = StatusConflict, Title = "Last office", TypeSlug = "last-active-office", Detail = "At least one office must stay active." },
        new() { Code = ErrorCodes.CategoryCodeExists, HttpStatus = StatusConflict, Title = "Code already used", TypeSlug = "category-code-exists", Detail = "Another category has this code." },
        new() { Code = ErrorCodes.CategoryNameExists, HttpStatus = StatusConflict, Title = "Name already used", TypeSlug = "category-name-exists", Detail = "Another category has this name." },
        new() { Code = ErrorCodes.LastActiveCategory, HttpStatus = StatusConflict, Title = "Last category", TypeSlug = "last-active-category", Detail = "At least one category must stay active." },
        new() { Code = ErrorCodes.ActivityTypeCodeExists, HttpStatus = StatusConflict, Title = "Code already used", TypeSlug = "activity-type-code-exists", Detail = "Another activity type has this code." },
        new() { Code = ErrorCodes.ActivityTypeNameExists, HttpStatus = StatusConflict, Title = "Name already used", TypeSlug = "activity-type-name-exists", Detail = "Another activity type has this name." },
        new() { Code = ErrorCodes.ActivityFlagsInvalid, HttpStatus = StatusUnprocessableEntity, Title = "Flags contradict", TypeSlug = "activity-flags-invalid", Detail = "Mandatory activities must count as work." },
        new() { Code = ErrorCodes.CategoryNotFound, HttpStatus = StatusUnprocessableEntity, Title = "Unknown category", TypeSlug = "category-not-found", Detail = "The work category does not exist." },
        new() { Code = ErrorCodes.CategoryInactive, HttpStatus = StatusUnprocessableEntity, Title = "Category is inactive", TypeSlug = "category-inactive", Detail = "Choose an active work category." },
        new() { Code = ErrorCodes.SettingUnknown, HttpStatus = StatusUnprocessableEntity, Title = "Unknown setting", TypeSlug = "setting-unknown", Detail = "There is no setting with this key." },
        new() { Code = ErrorCodes.SettingOutOfRange, HttpStatus = StatusUnprocessableEntity, Title = "Value not accepted", TypeSlug = "setting-out-of-range", Detail = "A setting is outside its allowed range." },
        new() { Code = ErrorCodes.SettingCrossFieldInvalid, HttpStatus = StatusUnprocessableEntity, Title = "Settings disagree", TypeSlug = "setting-cross-field-invalid", Detail = "The daily warning cannot be above the daily limit." },
        new() { Code = ErrorCodes.PasswordPolicyTooWeak, HttpStatus = StatusUnprocessableEntity, Title = "Password rules too weak", TypeSlug = "password-policy-too-weak", Detail = "At least three kinds of character must stay required." },
    ];
}
