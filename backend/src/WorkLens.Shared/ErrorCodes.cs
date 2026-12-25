namespace WorkLens.Shared;

/// <summary>Stable machine-readable error codes shared across the API and frontend.</summary>
public static class ErrorCodes
{
    public const string InternalError = "INTERNAL_ERROR";
    public const string ValidationFailed = "VALIDATION_FAILED";
    public const string MalformedRequest = "MALFORMED_REQUEST";
    public const string UnsupportedMediaType = "UNSUPPORTED_MEDIA_TYPE";
    public const string RouteNotFound = "ROUTE_NOT_FOUND";
    public const string ResourceNotFound = "RESOURCE_NOT_FOUND";
    public const string ConcurrencyConflict = "CONCURRENCY_CONFLICT";
    public const string PreconditionRequired = "PRECONDITION_REQUIRED";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string Forbidden = "FORBIDDEN";
    public const string UnknownField = "UNKNOWN_FIELD";
    public const string PageSizeTooLarge = "PAGE_SIZE_TOO_LARGE";
    public const string SortFieldInvalid = "SORT_FIELD_INVALID";
    public const string FilterFieldInvalid = "FILTER_FIELD_INVALID";
    public const string FilterOperatorInvalid = "FILTER_OPERATOR_INVALID";
    public const string InvalidCursor = "INVALID_CURSOR";
    public const string AuthInvalidCredentials = "AUTH_INVALID_CREDENTIALS";
    public const string AuthRefreshInvalid = "AUTH_REFRESH_INVALID";
    public const string AuthRefreshReused = "AUTH_REFRESH_REUSED";
    public const string AuthRefreshRace = "AUTH_REFRESH_RACE";
    public const string AuthClientHeaderMissing = "AUTH_CLIENT_HEADER_MISSING";
    public const string AuthTokenStale = "AUTH_TOKEN_STALE";
    public const string AuthPasswordChangeRequired = "AUTH_PASSWORD_CHANGE_REQUIRED";
    public const string AuthCurrentPasswordInvalid = "AUTH_CURRENT_PASSWORD_INVALID";
    public const string AuthPasswordPolicyViolation = "AUTH_PASSWORD_POLICY_VIOLATION";
    public const string AuthPasswordUnchanged = "AUTH_PASSWORD_UNCHANGED";
    public const string AuthRateLimited = "AUTH_RATE_LIMITED";
    public const string EmpEmailDuplicate = "EMP_EMAIL_DUPLICATE";
    public const string EmpRoleInvalid = "EMP_ROLE_INVALID";
    public const string EmpJoiningDateInvalid = "EMP_JOINING_DATE_INVALID";
    public const string EmpCannotResetSelf = "EMP_CANNOT_RESET_SELF";
    public const string RoleScopeExceedsCaller = "ROLE_SCOPE_EXCEEDS_CALLER";
    public const string EmpCannotDeactivateSelf = "EMP_CANNOT_DEACTIVATE_SELF";
    public const string EmpLastAdmin = "EMP_LAST_ADMIN";
    public const string EmpNotInactive = "EMP_NOT_INACTIVE";
    public const string EmpNotActive = "EMP_NOT_ACTIVE";
    public const string EmpRolesRequired = "EMP_ROLES_REQUIRED";
    public const string EmpCannotChangeOwnRoles = "EMP_CANNOT_CHANGE_OWN_ROLES";
    public const string EmpManagerInvalid = "EMP_MANAGER_INVALID";
    public const string EmpManagerCycle = "EMP_MANAGER_CYCLE";
    public const string EmpHasActiveReports = "EMP_HAS_ACTIVE_REPORTS";
    public const string RoleNotFound = "ROLE_NOT_FOUND";
    public const string RoleNameDuplicate = "ROLE_NAME_DUPLICATE";
    public const string RolePermissionsRequired = "ROLE_PERMISSIONS_REQUIRED";
    public const string RolePermissionInvalid = "ROLE_PERMISSION_INVALID";
    public const string RolePermissionDependencyMissing = "ROLE_PERMISSION_DEPENDENCY_MISSING";
    public const string RoleCannotGrantUnheld = "ROLE_CANNOT_GRANT_UNHELD";
    public const string RoleSystemProtected = "ROLE_SYSTEM_PROTECTED";
    public const string RoleInUse = "ROLE_IN_USE";
    public const string RoleLastRoleManager = "ROLE_LAST_ROLE_MANAGER";
    public const string RoleLimitReached = "ROLE_LIMIT_REACHED";
}
