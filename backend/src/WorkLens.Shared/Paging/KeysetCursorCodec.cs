using System.Security.Cryptography;
using System.Text;

namespace WorkLens.Shared.Paging;

/// <summary>Encodes and verifies HMAC-SHA256-signed base64url pagination cursors to prevent tampering.</summary>
public sealed class KeysetCursorCodec
{
    private const char PartSeparator = '.';
    private readonly byte[] _signingKey;

    public KeysetCursorCodec(byte[] signingKey)
    {
        if (signingKey is null || signingKey.Length == 0)
        {
            throw new ArgumentException("A non-empty cursor signing key is required.", nameof(signingKey));
        }

        _signingKey = [.. signingKey];
    }

    public string Encode(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var encodedPayload = ToBase64Url(Encoding.UTF8.GetBytes(payload));
        var signature = ComputeSignature(encodedPayload);
        return $"{encodedPayload}{PartSeparator}{ToBase64Url(signature)}";
    }

    public Result<string> Decode(string? cursor)
    {
        if (string.IsNullOrWhiteSpace(cursor))
        {
            return InvalidCursor();
        }

        var parts = cursor.Split(PartSeparator);
        if (parts.Length != 2)
        {
            return InvalidCursor();
        }

        if (!HasValidSignature(parts[0], parts[1]))
        {
            return InvalidCursor();
        }

        return DecodePayloadBytes(parts[0]);
    }

    private bool HasValidSignature(string encodedPayload, string encodedSignature)
    {
        if (!TryFromBase64Url(encodedSignature, out var providedSignature))
        {
            return false;
        }

        var expectedSignature = ComputeSignature(encodedPayload);
        return CryptographicOperations.FixedTimeEquals(providedSignature, expectedSignature);
    }

    private byte[] ComputeSignature(string encodedPayload)
    {
        var payloadBytes = Encoding.UTF8.GetBytes(encodedPayload);
        return HMACSHA256.HashData(_signingKey, payloadBytes);
    }

    private static Result<string> DecodePayloadBytes(string encodedPayload)
    {
        return TryFromBase64Url(encodedPayload, out var payloadBytes)
            ? Result.Success(Encoding.UTF8.GetString(payloadBytes))
            : InvalidCursor();
    }

    private static string ToBase64Url(byte[] bytes)
    {
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }

    private static bool TryFromBase64Url(string value, out byte[] bytes)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        var remainder = padded.Length % 4;
        if (remainder == 1)
        {
            bytes = [];
            return false;
        }

        if (remainder > 0)
        {
            padded += new string('=', 4 - remainder);
        }

        var buffer = new byte[(padded.Length * 3) / 4];
        if (Convert.TryFromBase64String(padded, buffer, out var bytesWritten))
        {
            bytes = buffer[..bytesWritten];
            return true;
        }

        bytes = [];
        return false;
    }

    private static Result<string> InvalidCursor()
    {
        var entry = ErrorCatalog.Resolve(ErrorCodes.InvalidCursor);
        return Result.Failure<string>(new Error(entry.Code, entry.MessageKey));
    }
}
