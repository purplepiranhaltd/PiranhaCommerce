using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace PiranhaCommerce.Customers;

/// <summary>Time-based one-time passwords (RFC 6238): six digits, thirty seconds, HMAC-SHA1, as every authenticator app expects.</summary>
public static class Totp
{
    public const int Period = 30;

    public static string NewSecret() => Base32.Encode(RandomNumberGenerator.GetBytes(20));

    public static long StepAt(DateTimeOffset when) => when.ToUnixTimeSeconds() / Period;

    public static string CodeFor(string secret, long step)
    {
        Span<byte> message = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(message, step);
        var hash = HMACSHA1.HashData(Base32.Decode(secret), message);
        var offset = hash[^1] & 0x0F;
        var binary = ((hash[offset] & 0x7F) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (binary % 1_000_000).ToString("D6");
    }

    /// <summary>The step a code is right for, allowing one step either way for clock drift, or null.</summary>
    public static long? Match(string secret, string code, DateTimeOffset now)
    {
        long? found = null;
        var current = StepAt(now);
        for (var step = current - 1; step <= current + 1; step++)
            if (CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(CodeFor(secret, step)), Encoding.ASCII.GetBytes(code)))
                found = step; // no early exit: the answer takes the same time whichever step matched
        return found;
    }
}
