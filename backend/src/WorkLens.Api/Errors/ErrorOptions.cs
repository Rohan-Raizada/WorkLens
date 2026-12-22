namespace WorkLens.Api.Errors;

/// <summary>Configuration for ProblemDetails error responses.</summary>
public sealed class ErrorOptions
{
    public const string SectionName = "Errors";

    public bool IncludeExceptionDetails { get; set; }

    public string TypeBaseUri { get; set; } = string.Empty;
}
