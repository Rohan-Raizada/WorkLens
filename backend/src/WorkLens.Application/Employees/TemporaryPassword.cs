using System.Security.Cryptography;

namespace WorkLens.Application.Employees;

/// <summary>A random 12-character password that satisfies the policy, without look-alike characters.</summary>
public static class TemporaryPassword
{
    private const int Length = 12;
    private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
    private const string Lower = "abcdefghijkmnpqrstuvwxyz";
    private const string Digits = "23456789";
    private const string Symbols = "!@#$%*-?";

    public static string Generate()
    {
        var everything = Upper + Lower + Digits + Symbols;
        char[] characters =
        [
            Pick(Upper), Pick(Lower), Pick(Digits), Pick(Symbols),
            .. RandomNumberGenerator.GetItems<char>(everything, Length - 4),
        ];
        RandomNumberGenerator.Shuffle<char>(characters);
        return new string(characters);
    }

    private static char Pick(string set) => set[RandomNumberGenerator.GetInt32(set.Length)];
}
