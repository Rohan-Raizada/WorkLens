using WorkLens.Shared;

namespace WorkLens.Application.Employees;

/// <summary>Checks a directory search (EMP-01 rules 1, 2 and 6).</summary>
public static class EmployeeSearchRules
{
    public const string Active = "ACTIVE";
    public const string Inactive = "INACTIVE";
    public const string All = "ALL";
    public const string DefaultSort = "name:asc";
    public static readonly IReadOnlyList<string> SortFields = ["name", "employeeCode", "email", "team", "status", "joiningDate"];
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

        var sort = string.IsNullOrEmpty(query.Sort) ? DefaultSort : query.Sort;
        var parts = sort.Split(':');
        if (parts.Length != 2 || !SortFields.Contains(parts[0], StringComparer.Ordinal) || parts[1] is not ("asc" or "desc"))
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, "sort", ["FORMAT"]);
        }

        return query with { Sort = sort, Search = string.IsNullOrEmpty(search) ? null : search, Status = status };
    }
}
