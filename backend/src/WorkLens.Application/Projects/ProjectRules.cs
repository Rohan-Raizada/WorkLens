using System.Text.RegularExpressions;
using WorkLens.Domain.Entities;
using WorkLens.Shared;

namespace WorkLens.Application.Projects;

/// <summary>Field checks for projects (PRJ-02 rules 1 to 5).</summary>
public static partial class ProjectRules
{
    public const string FormatCode = "FORMAT";
    private const int MinName = 3;
    private const int MaxName = 100;
    private const int MaxDescription = 2000;
    private const decimal MinHours = 0.5m;
    private const decimal MaxHours = 100000m;
    private static readonly DateOnly Earliest = new(2000, 1, 1);
    private static readonly DateOnly Latest = new(2100, 12, 31);

    public static ProjectInput Validate(ProjectInput input)
    {
        var name = (input.Name ?? string.Empty).Trim();
        Require(name.Length is >= MinName and <= MaxName && !name.Any(char.IsControl), "name");
        var code = input.Code ?? string.Empty;
        Require(CodePattern().IsMatch(code), "code");
        Require(Enum.GetNames<ProjectType>().Contains(input.Type, StringComparer.Ordinal), "type");
        var description = input.Description?.Trim();
        Require(description is null || description.Length <= MaxDescription, "description");
        var hours = input.EstimatedHours;
        Require(hours is null or (>= MinHours and <= MaxHours) && (hours ?? 0) % MinHours == 0, "estimatedHours");
        RequireDates(input.StartDate, input.EndDate);
        return input with { Name = name, Code = code, Description = string.IsNullOrEmpty(description) ? null : description };
    }

    private static void RequireDates(DateOnly? start, DateOnly? end)
    {
        Require(start is { } first && first >= Earliest && first <= Latest, "startDate");
        if (end is { } last && (last < start || last > Latest))
        {
            throw new DomainException(ErrorCodes.PrjDatesInvalid);
        }
    }

    private static void Require(bool isValid, string field)
    {
        if (!isValid)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, field, [FormatCode]);
        }
    }

    [GeneratedRegex("^[A-Z0-9]{2,10}$", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex CodePattern();
}
