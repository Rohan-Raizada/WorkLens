namespace WorkLens.Application.Offices;

/// <summary>What an administrator enters for an office.</summary>
public sealed record OfficeInput(string? Code, string? Name, string? TimeZoneId);
