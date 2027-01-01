namespace WorkLens.Shared;

/// <summary>Raised when a domain or validation failure should be returned as ProblemDetails with a stable error code.</summary>
public sealed class DomainException : Exception
{
    public DomainException()
        : this(ErrorCodes.InternalError)
    {
    }

    public DomainException(string errorCode)
        : this(errorCode, ErrorCatalog.Resolve(errorCode).Detail)
    {
    }

    public DomainException(string errorCode, string detail)
        : base(detail)
    {
        ErrorCode = errorCode;
        Detail = detail;
    }

    public DomainException(string message, Exception innerException)
        : base(message, innerException)
    {
        ErrorCode = ErrorCodes.InternalError;
        Detail = ErrorCatalog.Resolve(ErrorCodes.InternalError).Detail;
    }

    public string ErrorCode { get; }

    public string Detail { get; }

    public IReadOnlyDictionary<string, IReadOnlyList<FieldValidationError>>? FieldErrors { get; private init; }

    public string? CurrentVersion { get; private init; }

    public object? CurrentResource { get; private init; }

    public static DomainException Validation(
        IReadOnlyDictionary<string, IReadOnlyList<FieldValidationError>> fieldErrors)
    {
        return new DomainException(ErrorCodes.ValidationFailed)
        {
            FieldErrors = fieldErrors,
        };
    }

    public static DomainException PasswordPolicy(string field, IEnumerable<string> violations) =>
        ForField(ErrorCodes.AuthPasswordPolicyViolation, field, violations);

    /// <summary>A failure pinned to one input field, with a stable code for each thing wrong with it.</summary>
    public static DomainException ForField(string errorCode, string field, IEnumerable<string> codes)
    {
        var errors = codes.Select(code => new FieldValidationError(code, code)).ToList();
        return new DomainException(errorCode)
        {
            FieldErrors = new Dictionary<string, IReadOnlyList<FieldValidationError>>(StringComparer.Ordinal)
            {
                [field] = errors,
            },
        };
    }

    public static DomainException ConcurrencyConflict(string currentVersion, object? currentResource = null)
    {
        return new DomainException(ErrorCodes.ConcurrencyConflict)
        {
            CurrentVersion = currentVersion,
            CurrentResource = currentResource,
        };
    }
}
