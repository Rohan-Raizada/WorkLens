using WorkLens.Shared;

namespace WorkLens.Application.Calendar;

/// <summary>Checks week-off rules and applies them to a date (CFG-04 rules 4 and 5).</summary>
public static class WeekOffRules
{
    private const int MaxDays = 3;
    private const int MaxOccurrence = 5;
    private const int DaysPerWeek = 7;
    private const int MaxRangeDays = 366;

    /// <summary>Returns the rules with every occurrence spelled out.</summary>
    public static IReadOnlyList<WeekOffRule> Validate(IReadOnlyList<WeekOffRule>? rules)
    {
        var given = rules ?? [];
        var isValid = given.Count is > 0 and <= MaxDays
            && given.All(IsValid)
            && given.Select(rule => rule.Day).Distinct(StringComparer.Ordinal).Count() == given.Count;
        if (!isValid)
        {
            throw new DomainException(ErrorCodes.WeekOffInvalid);
        }

        return [.. given.Select(rule => new WeekOffRule(rule.Day, Spelled(rule.Occurrences)))];
    }

    /// <summary>What applies to an office that has not set its own week-offs.</summary>
    public static readonly IReadOnlyList<WeekOffRule> Default = [new("Saturday", []), new("Sunday", [])];

    public static void EnsureRange(DateOnly from, DateOnly to)
    {
        var days = to.DayNumber - from.DayNumber;
        if (days < 0)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "to", ["FORMAT"]);
        }

        if (days >= MaxRangeDays)
        {
            throw new DomainException(ErrorCodes.RangeTooLarge);
        }
    }

    public static bool IsWeekOff(IReadOnlyList<WeekOffRule> rules, DateOnly date)
    {
        var occurrence = ((date.Day - 1) / DaysPerWeek) + 1;
        var day = date.DayOfWeek.ToString();
        return rules.Any(rule => string.Equals(rule.Day, day, StringComparison.Ordinal)
            && Spelled(rule.Occurrences).Contains(occurrence));
    }

    /// <summary>A change may start this week at the earliest.</summary>
    public static void EnsureNotPast(DateOnly effectiveFrom, DateOnly today)
    {
        var sinceMonday = ((int)today.DayOfWeek + DaysPerWeek - 1) % DaysPerWeek;
        if (effectiveFrom < today.AddDays(-sinceMonday))
        {
            throw new DomainException(ErrorCodes.SettingEffectiveDateInPast);
        }
    }

    private static bool IsValid(WeekOffRule rule) =>
        Enum.GetNames<DayOfWeek>().Contains(rule.Day, StringComparer.Ordinal)
        && (rule.Occurrences ?? []).All(value => value is >= 1 and <= MaxOccurrence);

    private static IReadOnlyList<int> Spelled(IReadOnlyList<int>? occurrences) =>
        occurrences is { Count: > 0 }
            ? [.. occurrences.Distinct().Order()]
            : [.. Enumerable.Range(1, MaxOccurrence)];
}
