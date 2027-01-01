using System.Text.RegularExpressions;
using WorkLens.Shared;

namespace WorkLens.Application.BlockerTypes;

/// <summary>Field checks for blocker types (CFG-06 rule 1).</summary>
public static partial class BlockerTypeRules
{
    public const string FormatCode = "FORMAT";
    private const int MinName = 2;
    private const int MaxName = 60;

    public static BlockerTypeInput Validate(BlockerTypeInput input)
    {
        var code = input.Code ?? string.Empty;
        Require(CodePattern().IsMatch(code), "code");
        var name = (input.Name ?? string.Empty).Trim();
        Require(name.Length is >= MinName and <= MaxName && !name.Any(char.IsControl), "name");
        return new BlockerTypeInput(code, name);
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
