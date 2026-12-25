using System.Text.RegularExpressions;
using WorkLens.Domain.Entities;
using WorkLens.Shared;

namespace WorkLens.Application.ActivityTypes;

/// <summary>Field checks for activity types (CFG-02 rules 1, 2, 4 and 6).</summary>
public static partial class ActivityTypeRules
{
    public const string CodeField = "code";
    public const string NameField = "name";
    public const string BucketField = "bucket";
    public const string DurationField = "defaultDurationMinutes";
    public const string FormatCode = "FORMAT";
    private const int MinNameLength = 2;
    private const int MaxNameLength = 60;
    private const int MinDuration = 15;
    private const int MaxDuration = 1440;
    private const int DurationStep = 5;

    public static ActivityTypeInput Validate(ActivityTypeInput input)
    {
        var code = input.Code ?? string.Empty;
        Require(CodePattern().IsMatch(code), CodeField);
        var name = (input.Name ?? string.Empty).Trim();
        Require(name.Length is >= MinNameLength and <= MaxNameLength && !name.Any(char.IsControl), NameField);
        Require(Enum.GetNames<ReportingBucket>().Contains(input.Bucket, StringComparer.Ordinal), BucketField);
        var minutes = input.DefaultDurationMinutes;
        Require(minutes is null or (>= MinDuration and <= MaxDuration) && (minutes ?? 0) % DurationStep == 0, DurationField);
        if (input.Mandatory && !input.CountsAsWork)
        {
            throw new DomainException(ErrorCodes.ActivityFlagsInvalid);
        }

        return input with { Code = code, Name = name };
    }

    private static void Require(bool isValid, string field)
    {
        if (!isValid)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, field, [FormatCode]);
        }
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]{1,39}$", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex CodePattern();
}
