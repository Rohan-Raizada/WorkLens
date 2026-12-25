using WorkLens.Shared;

namespace WorkLens.Application.Offices;

/// <summary>Field checks for offices (CFG-04 rules 1 and 2).</summary>
public static class OfficeRules
{
    public const string CodeField = "code";
    public const string NameField = "name";
    public const string FormatCode = "FORMAT";
    private const int MinLength = 2;
    private const int MaxCodeLength = 20;
    private const int MaxNameLength = 60;

    public static OfficeInput Validate(OfficeInput input)
    {
        var code = (input.Code ?? string.Empty).Trim().ToUpperInvariant();
        if (code.Length is < MinLength or > MaxCodeLength || !code.All(IsCodeCharacter))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, CodeField, [FormatCode]);
        }

        var name = (input.Name ?? string.Empty).Trim();
        if (name.Length is < MinLength or > MaxNameLength || name.Any(char.IsControl))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, NameField, [FormatCode]);
        }

        return new OfficeInput(code, name, Zone(input.TimeZoneId));
    }

    // The IANA name is stored, never an offset, so daylight saving is handled by the platform.
    private static string Zone(string? id) =>
        TimeZoneInfo.TryFindSystemTimeZoneById((id ?? string.Empty).Trim(), out var zone) && zone.HasIanaId
            ? zone.Id
            : throw new DomainException(ErrorCodes.TimezoneInvalid);

    private static bool IsCodeCharacter(char value) => char.IsAsciiLetterOrDigit(value) || value is '-' or '_';
}
