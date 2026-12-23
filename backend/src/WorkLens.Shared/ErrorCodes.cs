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
}
