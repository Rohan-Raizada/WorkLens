namespace WorkLens.Application.Categories;

/// <summary>What an administrator enters for a category. The code is read only on create.</summary>
public sealed record CategoryInput(string? Code, string? Name, string? Description, int SortOrder);
