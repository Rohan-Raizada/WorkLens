using WorkLens.Shared;

namespace WorkLens.Application.Authentication;

/// <summary>Validates and normalizes email and password login inputs before any database lookup.</summary>
public static class LoginInputValidator
{
    public const int MaxEmailLength = 254;
    public const int MaxPasswordLength = 128;

    public static string NormalizeEmail(string rawEmail)
    {
        return rawEmail.Trim().ToLowerInvariant();
    }

    public static Result<LoginRequest> ValidateAndNormalize(LoginRequest request)
    {
        var normalizedEmail = NormalizeEmail(request.Email ?? string.Empty);

        if (string.IsNullOrEmpty(normalizedEmail)
            || normalizedEmail.Length > MaxEmailLength
            || !IsSimpleEmailFormat(normalizedEmail))
        {
            return ValidationFailure();
        }

        if (string.IsNullOrEmpty(request.Password) || request.Password.Length > MaxPasswordLength)
        {
            return ValidationFailure();
        }

        return Result.Success(new LoginRequest(normalizedEmail, request.Password));
    }

    private static bool IsSimpleEmailFormat(string email)
    {
        var atIndex = email.IndexOf('@', StringComparison.Ordinal);
        if (atIndex <= 0 || atIndex != email.LastIndexOf('@'))
        {
            return false;
        }

        var domain = email[(atIndex + 1)..];
        var dotIndex = domain.IndexOf('.', StringComparison.Ordinal);
        return dotIndex > 0 && dotIndex < domain.Length - 1 && !email.Contains(' ', StringComparison.Ordinal);
    }

    private static Result<LoginRequest> ValidationFailure()
    {
        var entry = ErrorCatalog.Resolve(ErrorCodes.ValidationFailed);
        return Result.Failure<LoginRequest>(new Error(entry.Code, entry.MessageKey));
    }
}
