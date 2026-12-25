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
}
