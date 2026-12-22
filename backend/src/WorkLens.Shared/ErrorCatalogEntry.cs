namespace WorkLens.Shared;

/// <summary>Metadata mapping an error code to its HTTP status, RFC 9457 fields and frontend message key.</summary>
public sealed record ErrorCatalogEntry
{
    public required string Code { get; init; }

    public required int HttpStatus { get; init; }

    public required string Title { get; init; }

    public required string TypeSlug { get; init; }

    public required string Detail { get; init; }

    public string MessageKey => $"errors.{Code}";
}
