using WorkLens.Shared;

namespace WorkLens.Application.Employees;

/// <summary>Checks a directory search (EMP-01 rules 1, 2 and 6).</summary>
public static class EmployeeSearchRules
{
    public const string Active = "ACTIVE";
    public const string Inactive = "INACTIVE";
    public const string All = "ALL";
    private const int MinSearch = 2;
    private const int MaxSearch = 100;

    public static EmployeeQuery Validate(EmployeeQuery query)
    {
        var search = query.Search?.Trim();
        if (search is { Length: > 0 and < MinSearch or > MaxSearch })
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "q", ["LENGTH"]);
        }

        var status = string.IsNullOrEmpty(query.Status) ? Active : query.Status;
        if (status is not (Active or Inactive or All))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "status", ["FORMAT"]);
        }

        return query with { Search = string.IsNullOrEmpty(search) ? null : search, Status = status };
    }
}
