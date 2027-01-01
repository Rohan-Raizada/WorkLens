using System.Globalization;
using System.Security.Cryptography;
using WorkLens.Application.Security;

namespace WorkLens.Infrastructure.Security;

/// <summary>PBKDF2-SHA256 password hasher with random salt and constant-time comparison.</summary>
public sealed class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int SaltSizeBytes = 16;
    private const int HashSizeBytes = 32;
    private const int IterationCount = 210_000;
    private const char PartSeparator = ':';

    public string HashPassword(string plainTextPassword)
    {
        ArgumentException.ThrowIfNullOrEmpty(plainTextPassword);

        var salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            plainTextPassword,
            salt,
            IterationCount,
            HashAlgorithmName.SHA256,
            HashSizeBytes);

        return $"{IterationCount}{PartSeparator}{Convert.ToBase64String(salt)}{PartSeparator}{Convert.ToBase64String(hash)}";
    }

    public bool VerifyPassword(string plainTextPassword, string storedHash)
    {
        if (string.IsNullOrEmpty(plainTextPassword) || string.IsNullOrWhiteSpace(storedHash))
        {
            return false;
        }

        var segments = storedHash.Split(PartSeparator);
        if (segments.Length != 3
            || !int.TryParse(segments[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var iterations)
            || iterations < 1)
        {
            return false;
        }

        var salt = Convert.FromBase64String(segments[1]);
        var expectedHash = Convert.FromBase64String(segments[2]);
        var actualHash = Rfc2898DeriveBytes.Pbkdf2(
            plainTextPassword,
            salt,
            iterations,
            HashAlgorithmName.SHA256,
            expectedHash.Length);

        return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
    }
}
