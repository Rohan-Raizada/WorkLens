namespace WorkLens.Application.Security;

/// <summary>Hashes and verifies user passwords using a salted, memory-safe key derivation function.</summary>
public interface IPasswordHasher
{
    string HashPassword(string plainTextPassword);

    bool VerifyPassword(string plainTextPassword, string storedHash);
}
