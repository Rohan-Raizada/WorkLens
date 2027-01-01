namespace WorkLens.Api.Configuration;

/// <summary>
/// Loads key=value pairs from a local .env file (Development/local convenience only).
/// Existing environment variables always take precedence.
/// </summary>
public static class DotEnvLoader
{
    private const string FileName = ".env";
    private const char CommentPrefix = '#';
    private const char KeyValueSeparator = '=';

    public static void LoadIfPresent()
    {
        if (!IsDevelopmentProcess())
        {
            return;
        }

        var envFilePath = FindEnvFilePath();
        if (envFilePath is null)
        {
            return;
        }

        foreach (var rawLine in File.ReadLines(envFilePath))
        {
            ApplyLine(rawLine.Trim());
        }
    }

    // Test hosts do not set this variable, so tests never pick up a developer's real database.
    private static bool IsDevelopmentProcess() => string.Equals(
        Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
        Environments.Development,
        StringComparison.OrdinalIgnoreCase);

    private static string? FindEnvFilePath()
    {
        var candidates = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), FileName),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", FileName)),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "backend", FileName)),
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    private static void ApplyLine(string line)
    {
        if (string.IsNullOrEmpty(line) || line[0] == CommentPrefix)
        {
            return;
        }

        var separatorIndex = line.IndexOf(KeyValueSeparator, StringComparison.Ordinal);
        if (separatorIndex <= 0)
        {
            return;
        }

        var key = line[..separatorIndex].Trim();
        var value = Unquote(line[(separatorIndex + 1)..].Trim());

        if (!string.IsNullOrEmpty(key) && Environment.GetEnvironmentVariable(key) is null)
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
        {
            return value[1..^1];
        }

        if (value.Length >= 2 && value[0] == '\'' && value[^1] == '\'')
        {
            return value[1..^1];
        }

        return value;
    }
}
