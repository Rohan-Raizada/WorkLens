namespace WorkLens.Shared;

/// <summary>A single field-level validation failure returned in ProblemDetails.</summary>
public sealed record FieldValidationError(string Code, string Message);
