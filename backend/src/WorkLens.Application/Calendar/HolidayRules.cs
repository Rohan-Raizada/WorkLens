using WorkLens.Domain.Entities;
using WorkLens.Shared;

namespace WorkLens.Application.Calendar;

/// <summary>Field checks for holidays (LVE-01 rules 1 and 4).</summary>
public static class HolidayRules
{
    public const string FormatCode = "FORMAT";
    public const int MinYear = 2000;
    public const int MaxYear = 2100;
    private const int MinName = 2;
    private const int MaxName = 100;

    public static HolidayInput Validate(HolidayInput input)
    {
        EnsureYear(input.Year);
        var name = (input.Name ?? string.Empty).Trim();
        if (name.Length is < MinName or > MaxName || name.Any(char.IsControl))
        {
            throw new DomainException(ErrorCodes.HolidayNameInvalid);
        }

        if (input.Date?.Year != input.Year)
        {
            throw new DomainException(ErrorCodes.HolidayDateOutOfYear);
        }

        return Enum.GetNames<HolidayKind>().Contains(input.Kind, StringComparer.Ordinal)
            ? input with { Name = name }
            : throw DomainException.ForField(ErrorCodes.ValidationFailed, "kind", [FormatCode]);
    }

    public static void EnsureYear(int year)
    {
        if (year is < MinYear or > MaxYear)
        {
            throw new DomainException(ErrorCodes.HolidayYearInvalid);
        }
    }

    /// <summary>The same month and day in another year; 29 February becomes 28 February.</summary>
    public static DateOnly CopyDate(DateOnly date, int year) =>
        new(year, date.Month, Math.Min(date.Day, DateTime.DaysInMonth(year, date.Month)));
}
