using System.Text.RegularExpressions;
using WorkLens.Shared;

namespace WorkLens.Application.Categories;

/// <summary>Field checks for categories (CFG-01 rules 1 to 3).</summary>
public static partial class CategoryRules
{
    public const string CodeField = "code";
    public const string NameField = "name";
    public const string DescriptionField = "description";
    public const string SortOrderField = "sortOrder";
    public const string FormatCode = "FORMAT";
    private const int MinNameLength = 2;
    private const int MaxNameLength = 60;
    private const int MaxDescriptionLength = 250;
    private const int MaxSortOrder = 9999;

    public static CategoryInput Validate(CategoryInput input)
    {
        var code = input.Code ?? string.Empty;
        Require(CodePattern().IsMatch(code), CodeField);
        var name = (input.Name ?? string.Empty).Trim();
        Require(name.Length is >= MinNameLength and <= MaxNameLength && !name.Any(char.IsControl), NameField);
        var description = input.Description?.Trim();
        Require(description is null || description.Length <= MaxDescriptionLength, DescriptionField);
        Require(input.SortOrder is >= 0 and <= MaxSortOrder, SortOrderField);
        return new CategoryInput(code, name, string.IsNullOrEmpty(description) ? null : description, input.SortOrder);
    }

    private static void Require(bool isValid, string field)
    {
        if (!isValid)
        {
            throw DomainException.ForField(ErrorCodes.ValidationFailed, field, [FormatCode]);
        }
    }

    [GeneratedRegex("^[A-Z][A-Z0-9_]{1,39}$", RegexOptions.ExplicitCapture, matchTimeoutMilliseconds: 1000)]
    private static partial Regex CodePattern();
}
