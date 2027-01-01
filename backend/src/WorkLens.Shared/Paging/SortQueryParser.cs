namespace WorkLens.Shared.Paging;

/// <summary>Parses sort query strings (for example "name:asc,createdUtc:desc") against a field whitelist.</summary>
public static class SortQueryParser
{
    private const char InstructionSeparator = ',';
    private const char DirectionSeparator = ':';
    private const string AscendingToken = "asc";
    private const string DescendingToken = "desc";

    public static Result<IReadOnlyList<SortInstruction>> Parse(
        string? rawSortQuery,
        IReadOnlySet<string> allowedFieldNames)
    {
        if (string.IsNullOrWhiteSpace(rawSortQuery))
        {
            return Result.Success<IReadOnlyList<SortInstruction>>([]);
        }

        var instructions = new List<SortInstruction>();
        var segments = rawSortQuery.Split(InstructionSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var segment in segments)
        {
            var parsed = ParseSegment(segment, allowedFieldNames);
            if (parsed.IsFailure)
            {
                return Result.Failure<IReadOnlyList<SortInstruction>>(parsed.Error);
            }

            instructions.Add(parsed.Value);
        }

        return Result.Success<IReadOnlyList<SortInstruction>>(instructions);
    }

    private static Result<SortInstruction> ParseSegment(string segment, IReadOnlySet<string> allowedFieldNames)
    {
        var parts = segment.Split(DirectionSeparator, StringSplitOptions.TrimEntries);
        var fieldName = parts[0];

        if (parts.Length > 2 || !allowedFieldNames.Contains(fieldName))
        {
            return InvalidSortField();
        }

        var directionResult = parts.Length == 1
            ? Result.Success(SortDirection.Ascending)
            : ParseDirection(parts[1]);

        return directionResult.IsFailure
            ? Result.Failure<SortInstruction>(directionResult.Error)
            : Result.Success(new SortInstruction(fieldName, directionResult.Value));
    }

    private static Result<SortDirection> ParseDirection(string directionToken)
    {
        if (string.Equals(directionToken, AscendingToken, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Success(SortDirection.Ascending);
        }

        if (string.Equals(directionToken, DescendingToken, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Success(SortDirection.Descending);
        }

        return Result.Failure<SortDirection>(InvalidSortField().Error);
    }

    private static Result<SortInstruction> InvalidSortField()
    {
        var entry = ErrorCatalog.Resolve(ErrorCodes.SortFieldInvalid);
        return Result.Failure<SortInstruction>(new Error(entry.Code, entry.MessageKey));
    }
}
