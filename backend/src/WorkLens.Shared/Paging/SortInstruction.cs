namespace WorkLens.Shared.Paging;

/// <summary>A single validated sort instruction targeting a whitelisted field name.</summary>
public sealed record SortInstruction(string FieldName, SortDirection Direction);
