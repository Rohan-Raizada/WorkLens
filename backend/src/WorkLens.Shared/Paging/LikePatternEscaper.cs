namespace WorkLens.Shared.Paging;

/// <summary>Escapes SQL Server LIKE wildcard characters so user input matches literally.</summary>
public static class LikePatternEscaper
{
    public static string EscapeForSqlLike(string rawText)
    {
        ArgumentNullException.ThrowIfNull(rawText);

        return rawText
            .Replace("[", "[[]", StringComparison.Ordinal)
            .Replace("%", "[%]", StringComparison.Ordinal)
            .Replace("_", "[_]", StringComparison.Ordinal);
    }
}
