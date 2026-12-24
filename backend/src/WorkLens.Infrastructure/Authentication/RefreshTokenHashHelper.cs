using System.Security.Cryptography;
using System.Text;

namespace WorkLens.Infrastructure.Authentication;

/// <summary>Generates high-entropy opaque refresh tokens and hashes them with SHA-256 before storage.</summary>
public static class RefreshTokenHashHelper
{
    private const int TokenSizeBytes = 32;

    public static string GenerateRawToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(TokenSizeBytes);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    public static string HashToken(string rawToken)
    {
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hashBytes);
    }
}
