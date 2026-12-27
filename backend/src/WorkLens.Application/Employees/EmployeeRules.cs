using System.Net.Mail;
using WorkLens.Shared;

namespace WorkLens.Application.Employees;

/// <summary>Checks a new account's input before anything is read or written (EMP-02 rules 1 to 3).</summary>
public static class EmployeeRules
{
    public const string FirstNameField = "firstName";
    public const string LastNameField = "lastName";
    public const string EmailField = "email";
    public const string DisplayNameField = "displayName";
    public const int MaxDisplayNameLength = 101;
    public const string JoiningDateField = "joiningDate";
    public const string RoleIdsField = "roleIds";
    public const int MaxNameLength = 50;
    public const int MaxEmailLength = 254;
    public const int MaxDaysAhead = 365;

    private const string RequiredCode = "REQUIRED";
    private const string FormatCode = "FORMAT";
    private static readonly DateOnly EarliestJoining = new(1990, 1, 1);

    /// <summary>Returns the input trimmed, with the email in lower case and roles listed once.</summary>
    public static NewEmployeeInput Validate(NewEmployeeInput input, DateOnly today)
    {
        var first = Name(input.FirstName, FirstNameField);
        var last = Name(input.LastName, LastNameField);
        var email = Email(input.Email);
        var joining = Joining(input.JoiningDate, today);
        var roles = (input.RoleIds ?? []).Distinct().ToList();
        if (roles.Count > 1)
        {
            throw new DomainException(ErrorCodes.EmpOneRole);
        }

        return roles.Count == 0
            ? throw Invalid(RoleIdsField, RequiredCode)
            : input with { FirstName = first, LastName = last, Email = email, JoiningDate = joining, RoleIds = roles };
    }

    /// <summary>The same checks for an edit, where the name is one field.</summary>
    public static EmployeeChanges Validate(EmployeeChanges changes, DateOnly today)
    {
        var name = (changes.DisplayName ?? string.Empty).Trim();
        var isValid = name.Length is > 0 and <= MaxDisplayNameLength && !name.Any(char.IsControl);
        return isValid
            ? changes with { DisplayName = name, Email = Email(changes.Email), JoiningDate = Joining(changes.JoiningDate, today) }
            : throw Invalid(DisplayNameField, FormatCode);
    }

    private static string Name(string? value, string field)
    {
        var name = (value ?? string.Empty).Trim();
        var isValid = name.Length is > 0 and <= MaxNameLength && !name.Any(char.IsControl);
        return isValid ? name : throw Invalid(field, FormatCode);
    }

    private static string Email(string? value)
    {
        var email = (value ?? string.Empty).Trim().ToLowerInvariant();
        var isValid = email.Length <= MaxEmailLength
            && MailAddress.TryCreate(email, out var parsed)
            && string.Equals(parsed.Address, email, StringComparison.Ordinal);
        return isValid ? email : throw Invalid(EmailField, FormatCode);
    }

    private static DateOnly Joining(DateOnly? value, DateOnly today) =>
        value is { } date && date >= EarliestJoining && date <= today.AddDays(MaxDaysAhead)
            ? date
            : throw DomainException.ForField(ErrorCodes.EmpJoiningDateInvalid, JoiningDateField, [FormatCode]);

    private static DomainException Invalid(string field, string code) =>
        DomainException.ForField(ErrorCodes.ValidationFailed, field, [code]);
}
