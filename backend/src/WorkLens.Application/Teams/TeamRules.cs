using WorkLens.Shared;

namespace WorkLens.Application.Teams;

/// <summary>Field checks for teams (EMP-05 rules 1 and 4).</summary>
public static class TeamRules
{
    public const string LengthCode = "LENGTH";
    public const int MaxMembersPerRequest = 100;
    private const int MinName = 2;
    private const int MaxName = 80;
    private const int MaxDescription = 300;

    public static TeamInput Validate(TeamInput input)
    {
        var name = (input.Name ?? string.Empty).Trim();
        if (name.Length is < MinName or > MaxName || name.Any(char.IsControl))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "name", [LengthCode]);
        }

        var description = input.Description?.Trim();
        if (description is { Length: > MaxDescription })
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "description", [LengthCode]);
        }

        return input with { Name = name, Description = string.IsNullOrEmpty(description) ? null : description };
    }

    public static IReadOnlyList<Guid> ValidateMembers(MembersInput input)
    {
        Guid[] ids = [.. (input.EmployeeIds ?? []).Distinct()];
        return ids.Length is > 0 and <= MaxMembersPerRequest
            ? ids
            : throw DomainException.ForField(ErrorCodes.ValidationFailed, "employeeIds", [LengthCode]);
    }
}
