using WorkLens.Shared;

namespace WorkLens.Api.Errors;

/// <summary>Inputs needed to construct a WorkLens ProblemDetails response.</summary>
public sealed record ProblemDescriptor(ErrorCatalogEntry Entry, string Detail)
{
    public IReadOnlyDictionary<string, IReadOnlyList<FieldValidationError>>? FieldErrors { get; init; }

    public string? CurrentVersion { get; init; }

    public object? CurrentResource { get; init; }
}
